using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DigitalQueue.Services;

public sealed class SettingsStore(DigitalQueueDbContext db, RequestScope scope, ServiceCalendar calendar)
{
    public static void CheckVersion(byte[] current, byte[]? expected) =>
        Require(expected != null && current.SequenceEqual(expected), "Settings changed. Reload before saving.");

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
                Require(group.All(t => slots.Contains(t.AppointmentTime!.Value)), "Hours conflict with an existing appointment.");
            }
        }
    }

    public async Task CheckPrefix(Service service, CancellationToken ct)
    {
        var org = scope.Organization.Prefix;
        var prefix = (org.Length == 0 ? "" : org + "-") + service.Prefix;
        Require(!await db.Tokens.AnyAsync(t => t.ServiceId != service.ServiceId && t.BookingDate >= scope.Today &&
            t.DisplayToken != null && EF.Functions.Like(t.DisplayToken, prefix + "[0-9]%"), ct),
            "Another service has already issued tickets with this prefix.");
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
            "Time zone cannot be changed while active tickets exist.");

        var holidayByDate = newHolidays.ToDictionary(h => h.Date, h => h.Name);
        var holidayConflicts = activeTokens
            .Where(t => holidayByDate.ContainsKey(t.BookingDate))
            .GroupBy(t => t.BookingDate)
            .OrderBy(g => g.Key)
            .ToList();
        if (holidayConflicts.Count > 0)
        {
            var details = string.Join("; ", holidayConflicts.Take(3)
                .Select(g => $"{holidayByDate[g.Key]} ({g.Key:yyyy-MM-dd}): {g.Count()} active booking(s)"));
            Require(false, $"Holiday conflicts with existing bookings — {details}. Existing appointments were not changed.");
        }

        var dayMap = newWorkingDays.ToDictionary(w => w.DayOfWeek);
        var closedDayConflicts = activeTokens
            .Where(t => t.BookingDate >= scope.Today && (!dayMap.TryGetValue((byte)t.BookingDate.DayOfWeek, out var d) || !d.IsOpen))
            .GroupBy(t => t.BookingDate.DayOfWeek)
            .OrderBy(g => g.Key)
            .ToList();
        if (closedDayConflicts.Count > 0)
        {
            var details = string.Join("; ", closedDayConflicts.Select(g => $"{g.Key}: {g.Count()} active booking(s)"));
            Require(false, $"Closing weekday(s) conflicts with existing bookings — {details}.");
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
                        $"Cannot change {(DayOfWeek)d.DayOfWeek} hours ({d.Opens:HH\\:mm}–{d.Closes:HH\\:mm}): {service.Name} has a break outside this window.");
                    Require(Window.Split(d.Opens, d.Closes, breaks).Any(w => w.Length >= service.EstimatedDurationMinutes),
                        $"Cannot change {(DayOfWeek)d.DayOfWeek} hours: {service.Name} needs room for at least one {service.EstimatedDurationMinutes}-minute service.");
                }
            }
            else
            {
                foreach (var row in service.Schedule.Where(s => s.IsOpen))
                {
                    var orgDay = dayMap[row.DayOfWeek];
                    Require(orgDay.IsOpen,
                        $"Cannot close {(DayOfWeek)row.DayOfWeek}: service '{service.Name}' is scheduled open on that day.");
                    Require(row.Opens >= orgDay.Opens && row.Closes <= orgDay.Closes,
                        $"Cannot set {(DayOfWeek)row.DayOfWeek} hours to {orgDay.Opens:HH\\:mm}–{orgDay.Closes:HH\\:mm}: service '{service.Name}' operates {row.Opens:HH\\:mm}–{row.Closes:HH\\:mm}.");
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
                                $"Cannot shrink {(DayOfWeek)d.DayOfWeek} hours: counter '{desk.Name}' ({service.Name}) operates {co:HH\\:mm}–{cc:HH\\:mm}.");
                        }
                        Require(ServiceCalendar.Intervals(effOpens, effCloses, effBreaks, desk).Any(w => w.Length >= service.EstimatedDurationMinutes),
                            $"Cannot shrink {(DayOfWeek)d.DayOfWeek} hours: counter '{desk.Name}' ({service.Name}) would have no room for a full service.");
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
                Require(windows.Any(w => w.Start <= start && start + service.EstimatedDurationMinutes <= w.End),
                    $"Cannot change {(DayOfWeek)d.DayOfWeek} hours: {service.Name} has an appointment on {booking.BookingDate:yyyy-MM-dd} at {booking.AppointmentTime:HH\\:mm}.");
            }
        }
    }

    public void Touch(Service service) => db.Entry(service).Property(s => s.Name).IsModified = true;
    public void Touch(Counter desk) => db.Entry(desk).Property(c => c.Name).IsModified = true;
}
