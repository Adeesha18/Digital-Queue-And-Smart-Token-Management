using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DigitalQueue.Services;

public sealed class SettingsStore(DigitalQueueDbContext db, RequestScope scope, ServiceCalendar calendar)
{
    public static void CheckVersion(byte[] current, byte[]? expected) =>
        Require(expected != null && current.SequenceEqual(expected), Messages.SettingsChanged);

    public async Task Audit(string resource, object before, object after, CancellationToken ct)
    {
        db.ConfigurationHistory.Add(new ConfigurationChange
        {
            ActorId = scope.Id, ChangedAtUtc = DateTime.UtcNow, Resource = resource,
            Before = JsonSerializer.Serialize(before), After = JsonSerializer.Serialize(after)
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task ProtectAppointments(Service service, CancellationToken ct, Counter? only = null)
    {
        var query = db.Tokens.Where(t => t.ServiceId == service.ServiceId && t.IsActiveBooking &&
            t.BookingDate >= scope.Today && t.ProviderId != null);
        if (only != null) query = query.Where(t => t.ProviderId == only.CounterId);
        var bookings = await query.Select(t => new { t.ProviderId, t.BookingDate, t.AppointmentTime }).ToListAsync(ct);

        var desks = only == null ? await db.Counters.Where(c => c.ServiceId == service.ServiceId).ToListAsync(ct) : [only];
        foreach (var desk in desks)
        {
            if (desk.IsActive) calendar.ValidateCounter(service, desk);
            foreach (var group in bookings.Where(t => t.ProviderId == desk.CounterId).GroupBy(t => t.BookingDate))
            {
                var slots = calendar.Slots(service, group.Key, desk, existing: true).ToHashSet();
                Require(group.All(t => slots.Contains(t.AppointmentTime!.Value)), Messages.AppointmentConflict);
            }
        }
    }

    public async Task CheckPrefix(Service service, CancellationToken ct)
    {
        var org = scope.Organization.Prefix;
        var prefix = (org.Length == 0 ? "" : org + Patterns.PrefixSeparator) + service.Prefix;
        Require(!await db.Tokens.AnyAsync(t => t.ServiceId != service.ServiceId && t.BookingDate >= scope.Today &&
            t.DisplayToken != null && EF.Functions.Like(t.DisplayToken, prefix + Patterns.IssuedNumberSuffix), ct),
            Messages.PrefixInUse);
    }

    public async Task ProtectOrganizationChange(
        List<(byte DayOfWeek, bool IsOpen, TimeOnly Opens, TimeOnly Closes)> newWorkingDays,
        List<(string Name, DateOnly Date)> newHolidays,
        bool zoneChange,
        CancellationToken ct)
    {
        var activeTokens = await db.Tokens
            .Where(t => t.IsActiveBooking && (t.BookingDate >= scope.Today || t.OccupiesCounter))
            .Select(t => new { t.ServiceId, t.ProviderId, t.BookingDate, t.AppointmentTime, ServiceName = t.Service.Name })
            .ToListAsync(ct);

        Require(!zoneChange || activeTokens.Count == 0,
            Messages.ZoneConflict);

        var holidayByDate = newHolidays.ToDictionary(h => h.Date, h => h.Name);
        var holidayConflicts = activeTokens
            .Where(t => holidayByDate.ContainsKey(t.BookingDate))
            .GroupBy(t => t.BookingDate)
            .OrderBy(g => g.Key)
            .ToList();
        if (holidayConflicts.Count > 0)
        {
            var details = string.Join(Patterns.ConflictSeparator, holidayConflicts.Take(Limits.ConflictExamples)
                .Select(g => string.Format(Messages.HolidayBookingCount, holidayByDate[g.Key], g.Key, g.Count())));
            Require(false, string.Format(Messages.HolidayConflict, details));
        }

        var dayMap = newWorkingDays.ToDictionary(w => w.DayOfWeek);
        var closedDayConflicts = activeTokens
            .Where(t => t.BookingDate >= scope.Today && (!dayMap.TryGetValue((byte)t.BookingDate.DayOfWeek, out var d) || !d.IsOpen))
            .GroupBy(t => t.BookingDate.DayOfWeek)
            .OrderBy(g => g.Key)
            .ToList();
        if (closedDayConflicts.Count > 0)
        {
            var details = string.Join(Patterns.ConflictSeparator, closedDayConflicts.Select(g => string.Format(Messages.WeekdayBookingCount, g.Key, g.Count())));
            Require(false, string.Format(Messages.WeekdayConflict, details));
        }

        var services = await db.Services.Include(s => s.Schedule).ToListAsync(ct);
        var counters = await db.Counters.ToListAsync(ct);

        foreach (var service in services)
        {
            if (service.InheritOrganizationHours)
            {
                foreach (var d in newWorkingDays.Where(w => w.IsOpen))
                {
                    var breaks = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.DayOfWeek)?.Breaks ?? [];
                    Require(breaks.All(b => b.Start >= d.Opens && b.End <= d.Closes),
                        string.Format(Messages.BreakOutsideHours, (DayOfWeek)d.DayOfWeek, d.Opens, d.Closes, service.Name));
                    Require(Window.Split(d.Opens, d.Closes, breaks).Any(w => w.Length >= service.EstimatedDurationMinutes),
                        string.Format(Messages.InsufficientServiceHours, (DayOfWeek)d.DayOfWeek, service.Name, service.EstimatedDurationMinutes));
                }
            }
            else
            {
                foreach (var row in service.Schedule.Where(s => s.IsOpen))
                {
                    var orgDay = dayMap[row.DayOfWeek];
                    Require(orgDay.IsOpen,
                        string.Format(Messages.CannotCloseDay, (DayOfWeek)row.DayOfWeek, service.Name));
                    Require(row.Opens >= orgDay.Opens && row.Closes <= orgDay.Closes,
                        string.Format(Messages.ServiceHoursConflict, (DayOfWeek)row.DayOfWeek, orgDay.Opens, orgDay.Closes, service.Name, row.Opens, row.Closes));
                }
            }

            if (service.IsActive)
            {
                foreach (var desk in counters.Where(c => c.ServiceId == service.ServiceId && c.IsActive))
                {
                    foreach (var d in newWorkingDays.Where(w => w.IsOpen))
                    {
                        var row = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.DayOfWeek);
                        if (!service.InheritOrganizationHours && (row == null || !row.IsOpen)) continue;
                        var effOpens = service.InheritOrganizationHours ? d.Opens : row!.Opens;
                        var effCloses = service.InheritOrganizationHours ? d.Closes : row!.Closes;
                        var effBreaks = row?.Breaks ?? [];
                        if (desk.Opens is TimeOnly co && desk.Closes is TimeOnly cc)
                        {
                            Require(co >= effOpens && cc <= effCloses,
                                string.Format(Messages.CounterHoursConflict, (DayOfWeek)d.DayOfWeek, desk.Name, service.Name, co, cc));
                        }
                        Require(ServiceCalendar.Intervals(effOpens, effCloses, effBreaks, desk).Any(w => w.Length >= service.EstimatedDurationMinutes),
                            string.Format(Messages.CounterCapacityConflict, (DayOfWeek)d.DayOfWeek, desk.Name, service.Name));
                    }
                }
            }

            var serviceBookings = activeTokens.Where(t => t.ServiceId == service.ServiceId && t.ProviderId != null && t.AppointmentTime != null && t.BookingDate >= scope.Today).ToList();
            foreach (var booking in serviceBookings)
            {
                var d = dayMap[(byte)booking.BookingDate.DayOfWeek];
                var row = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.DayOfWeek);
                var effOpens = service.InheritOrganizationHours ? d.Opens : (row?.Opens ?? d.Opens);
                var effCloses = service.InheritOrganizationHours ? d.Closes : (row?.Closes ?? d.Closes);
                var effBreaks = row?.Breaks ?? [];
                var desk = counters.SingleOrDefault(c => c.CounterId == booking.ProviderId);
                var windows = ServiceCalendar.Intervals(effOpens, effCloses, effBreaks, desk);
                int start = Window.Minute(booking.AppointmentTime!.Value);
                Require(windows.Any(w => w.ContainsSlot(start, service.EstimatedDurationMinutes)),
                    string.Format(Messages.AppointmentHoursConflict, (DayOfWeek)d.DayOfWeek, service.Name, booking.BookingDate, booking.AppointmentTime));
            }
        }
    }

    // Child-only calendar edits must also advance the organization's row version.
    public void Touch(DigitalQueue.Data.Entities.ServiceProvider organization) =>
        db.Entry(organization).Property(p => p.Name).IsModified = true;

    public void Touch(Service service) => db.Entry(service).Property(s => s.Name).IsModified = true;
    public void Touch(Counter desk) => db.Entry(desk).Property(c => c.Name).IsModified = true;
}
