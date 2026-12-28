using System.Text.Json;

namespace DigitalQueue.Services;

public sealed class SettingsStore(
    ISettingsRepository repository,
    RequestScope scope,
    ServiceCalendar calendar)
{
    public static void CheckVersion(byte[] current, byte[]? expected)
    {
        Require(expected != null && current.SequenceEqual(expected), Messages.SettingsChanged);
    }

    public async Task Audit(SettingsAudit audit, CancellationToken ct)
    {
        await repository.SaveAudit(new ConfigurationChange
        {
            ActorId = scope.Id,
            ChangedAtUtc = DateTime.UtcNow,
            Resource = audit.Resource,
            Before = JsonSerializer.Serialize(audit.Before),
            After = JsonSerializer.Serialize(audit.After)
        }, ct);
    }

    public async Task ProtectAppointments(Service service, CancellationToken ct, Counter? only = null)
    {
        var filter = new AppointmentFilter(service.ServiceId, scope.Today, only?.CounterId);
        var bookings = await repository.Appointments(filter, ct);
        var desks = only == null ? await repository.Counters(service.ServiceId, ct) : [only];
        foreach (var desk in desks)
        {
            if (desk.IsActive) calendar.ValidateCounter(service, desk);
            foreach (var group in bookings.Where(t => t.ProviderId == desk.CounterId).GroupBy(t => t.BookingDate))
            {
                var slots = calendar.ExistingSlots(service, group.Key, desk).ToHashSet();
                Require(group.All(t => slots.Contains(t.AppointmentTime!.Value)), Messages.AppointmentConflict);
            }
        }
    }

    public async Task CheckPrefix(Service service, CancellationToken ct)
    {
        var org = scope.Organization.Prefix;
        var prefix = (org.Length == 0 ? "" : org + Patterns.PrefixSeparator) + service.Prefix;
        var filter = new PrefixFilter(service.ServiceId, scope.Today, prefix);
        Require(!await repository.PrefixInUse(filter, ct), Messages.PrefixInUse);
    }

    public async Task ProtectOrganizationChange(OrganizationSettings settings, bool zoneChange, CancellationToken ct)
    {
        var newWorkingDays = settings.WorkingDays;
        var activeTokens = await repository.ActiveBookings(scope.Today, ct);

        Require(!zoneChange || activeTokens.Count == 0,
            Messages.ZoneConflict);

        CheckHolidayConflicts(settings.Holidays, activeTokens);
        var dayMap = newWorkingDays.ToDictionary(day => day.Day);
        CheckClosedDays(dayMap, activeTokens);

        var services = await repository.ServicesWithSchedules(ct);
        var counters = await repository.Counters(null, ct);

        foreach (var service in services)
        {
            if (service.InheritOrganizationHours)
            {
                foreach (var d in newWorkingDays.Where(w => w.IsOpen))
                {
                    var breaks = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.Day)?.Breaks ?? [];
                    Require(breaks.All(b => b.Start >= d.Opens && b.End <= d.Closes),
                        string.Format(Messages.BreakOutsideHours, (DayOfWeek)d.Day, d.Opens, d.Closes, service.Name));
                    Require(Window.Split(d.Opens, d.Closes, breaks).Any(w => w.Length >= service.EstimatedDurationMinutes),
                        string.Format(Messages.InsufficientServiceHours, (DayOfWeek)d.Day, service.Name, service.EstimatedDurationMinutes));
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
                        var row = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.Day);
                        if (!service.InheritOrganizationHours && (row == null || !row.IsOpen)) continue;
                        var effOpens = service.InheritOrganizationHours ? d.Opens : row!.Opens;
                        var effCloses = service.InheritOrganizationHours ? d.Closes : row!.Closes;
                        var effBreaks = row?.Breaks ?? [];
                        if (desk.Opens is TimeOnly co && desk.Closes is TimeOnly cc)
                        {
                            Require(co >= effOpens && cc <= effCloses,
                                string.Format(Messages.CounterHoursConflict, (DayOfWeek)d.Day, desk.Name, service.Name, co, cc));
                        }
                        Require(ServiceCalendar.Intervals(new OperatingHours(effOpens, effCloses, effBreaks), desk).Any(w => w.Length >= service.EstimatedDurationMinutes),
                            string.Format(Messages.CounterCapacityConflict, (DayOfWeek)d.Day, desk.Name, service.Name));
                    }
                }
            }

            var serviceBookings = activeTokens.Where(t => t.ServiceId == service.ServiceId && t.ProviderId != null && t.AppointmentTime != null && t.BookingDate >= scope.Today).ToList();
            foreach (var booking in serviceBookings)
            {
                var d = dayMap[(byte)booking.BookingDate.DayOfWeek];
                var row = service.Schedule.SingleOrDefault(s => s.DayOfWeek == d.Day);
                var effOpens = service.InheritOrganizationHours ? d.Opens : (row?.Opens ?? d.Opens);
                var effCloses = service.InheritOrganizationHours ? d.Closes : (row?.Closes ?? d.Closes);
                var effBreaks = row?.Breaks ?? [];
                var desk = counters.SingleOrDefault(c => c.CounterId == booking.ProviderId);
                var windows = ServiceCalendar.Intervals(new OperatingHours(effOpens, effCloses, effBreaks), desk);
                int start = Window.Minute(booking.AppointmentTime!.Value);
                Require(windows.Any(w => w.ContainsSlot(start, service.EstimatedDurationMinutes)),
                    string.Format(Messages.AppointmentHoursConflict, (DayOfWeek)d.Day, service.Name, booking.BookingDate, booking.AppointmentTime));
            }
        }
    }

    private static void CheckHolidayConflicts(List<HolidayItem> holidays, List<AppointmentSummary> activeTokens)
    {
        var holidayByDate = holidays.ToDictionary(h => h.Date, h => h.Name);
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
    }

    private void CheckClosedDays(
        Dictionary<byte, WorkingDayItem> dayMap,
        List<AppointmentSummary> activeTokens)
    {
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
    }
}
