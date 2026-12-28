namespace DigitalQueue.Services;

// Minute offsets from local midnight. Half-open intervals never wrap into tomorrow.
public readonly record struct Window(int Start, int End)
{
    public static int Minute(TimeOnly time)
    {
        return time.Hour * CalendarRules.MinutesPerHour + time.Minute;
    }

    public static TimeOnly Clock(int minute)
    {
        return TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute));
    }

    public int Length => End - Start;

    public bool ContainsSlot(int minute, int duration)
    {
        return duration > 0 && minute >= Start && minute + duration <= End && (minute - Start) % duration == 0;
    }

    public static void Validate(TimeOnly open, TimeOnly close, List<ServiceBreak> breaks)
    {
        Require(open < close && WholeMinute(open) && WholeMinute(close), Messages.InvalidHours, StatusCodes.Status400BadRequest);
        Require(breaks != null && breaks.All(b => b != null && !string.IsNullOrWhiteSpace(b.Name) && b.Name.Length <= Limits.BreakNameLength),
            Messages.BreakNameRequired, StatusCodes.Status400BadRequest);
        var cursor = open;
        foreach (var b in breaks!.OrderBy(b => b.Start))
        {
            Require(cursor <= b.Start && b.Start < b.End && b.End <= close && WholeMinute(b.Start) && WholeMinute(b.End),
                Messages.InvalidBreaks, StatusCodes.Status400BadRequest);
            cursor = b.End;
        }
        static bool WholeMinute(TimeOnly t) => t.Ticks % TimeSpan.TicksPerMinute == 0;
    }

    public static IEnumerable<Window> Split(TimeOnly open, TimeOnly close, IEnumerable<ServiceBreak> breaks)
    {
        int cursor = Minute(open), end = Minute(close);
        foreach (var b in breaks!.OrderBy(b => b.Start))
        {
            int stop = Math.Min(end, Minute(b.Start));
            if (cursor < stop) yield return new(cursor, stop);
            cursor = Math.Max(cursor, Minute(b.End));
        }
        if (cursor < end) yield return new(cursor, end);
    }
}

public readonly record struct DayHours(bool IsOpen, TimeOnly Opens, TimeOnly Closes);

public sealed class ServiceCalendar(RequestScope scope)
{
    public int Duration(Service service)
    {
        Require(service.EstimatedDurationMinutes > 0,
            Messages.DurationRequired, StatusCodes.Status409Conflict);
        return service.EstimatedDurationMinutes;
    }

    public int EffectiveDuration(Service service, IEnumerable<double> samples)
    {
        var valid = samples.Where(m => m > 0).ToArray();
        return valid.Length >= CalendarRules.MinimumSamplesForActualAverage
            ? (int)Math.Ceiling(valid.Average())
            : Duration(service);
    }

    public OrganizationHoliday? Holiday(DateOnly date)
    {
        return scope.Organization.Holidays.FirstOrDefault(h => h.Date == date);
    }

    public DayHours OrgDay(byte day)
    {
        var org = scope.Organization;
        var row = org.WorkingDays.SingleOrDefault(w => w.DayOfWeek == day);
        return row != null ? new(row.IsOpen, row.Opens, row.Closes) : new(false, org.Opens, org.Closes);
    }

    public EffectiveSchedule ServiceDay(Service service, byte day)
    {
        var orgDay = OrgDay(day);
        var closed = new EffectiveSchedule
        {
            IsOpen = false,
            Opens = orgDay.Opens,
            Closes = orgDay.Closes
        };
        if (!orgDay.IsOpen)
        {
            return closed;
        }

        var row = service.Schedule.SingleOrDefault(schedule => schedule.DayOfWeek == day);
        if (service.InheritOrganizationHours)
        {
            return closed with { IsOpen = true, Breaks = row?.Breaks ?? [] };
        }

        if (row == null || !row.IsOpen)
        {
            return closed;
        }

        var opens = row.Opens > orgDay.Opens ? row.Opens : orgDay.Opens;
        var closes = row.Closes < orgDay.Closes ? row.Closes : orgDay.Closes;
        if (opens >= closes)
        {
            return closed;
        }

        return new EffectiveSchedule
        {
            IsOpen = true,
            Opens = opens,
            Closes = closes,
            Breaks = row.Breaks
        };
    }

    public string? ClosureReason(Service service, DateOnly date)
    {
        if (!service.IsActive) return Messages.DisabledService;
        if (Holiday(date) is OrganizationHoliday holiday)
            return string.Format(Messages.HolidayClosure, holiday.Name);
        if (!OrgDay((byte)date.DayOfWeek).IsOpen)
            return string.Format(Messages.OrganizationClosed, date.DayOfWeek);
        if (!ServiceDay(service, (byte)date.DayOfWeek).IsOpen)
            return string.Format(Messages.ServiceClosedOnDay, service.Name, date.DayOfWeek);
        return null;
    }

    public Window[] Windows(Service service, DateOnly date, Counter? desk = null)
    {
        if (Holiday(date) != null) return [];
        var effective = ServiceDay(service, (byte)date.DayOfWeek);
        if (!effective.IsOpen) return [];
        return Intervals(new OperatingHours(effective.Opens, effective.Closes, effective.Breaks), desk);
    }

    public static Window[] Intervals(OperatingHours hours, Counter? desk)
    {
        var (opens, closes, breaks) = hours;
        var open = desk?.Opens is TimeOnly start && start > opens ? start : opens;
        var close = desk?.Closes is TimeOnly end && end < closes ? end : closes;
        if (open >= close) return [];
        return Window.Split(open, close, breaks.Concat(desk?.Breaks ?? [])).ToArray();
    }

    public IEnumerable<TimeOnly> Slots(Service service, DateOnly date, Counter desk)
    {
        return GetSlots(service, desk, new SlotQuery(date, Existing: false));
    }

    public IEnumerable<TimeOnly> ExistingSlots(Service service, DateOnly date, Counter desk)
    {
        return GetSlots(service, desk, new SlotQuery(date, Existing: true));
    }

    private IEnumerable<TimeOnly> GetSlots(Service service, Counter desk, SlotQuery query)
    {
        var (date, existing) = query;
        if (!existing && (!service.Appointments || !scope.Organization.Appointments ||
            (date == scope.Today && desk.Offline))) yield break;
        int duration = Duration(service);
        foreach (var window in Windows(service, date, desk))
            for (int minute = window.Start; window.ContainsSlot(minute, duration); minute += duration)
                if (existing || date > scope.Today || Window.Clock(minute) > scope.Now)
                    yield return Window.Clock(minute);
    }

    public void ValidateCounter(Service service, Counter desk)
    {
        int duration = Duration(service);
        for (byte day = 0; day < CalendarRules.DaysPerWeek; day++)
        {
            var effective = ServiceDay(service, day);
            if (!effective.IsOpen) continue;
            if (desk.Opens is TimeOnly open && desk.Closes is TimeOnly close)
            {
                Require(open >= effective.Opens && close <= effective.Closes,
                    string.Format(Messages.CounterOutsideService, (DayOfWeek)day, effective.Opens, effective.Closes), StatusCodes.Status400BadRequest);
            }
            Require(Intervals(new OperatingHours(effective.Opens, effective.Closes, effective.Breaks), desk).Any(w => w.Length >= duration),
                string.Format(Messages.CounterDurationConflict, (DayOfWeek)day));
        }
    }

    public static int ReadyAt(Counter desk, int duration, TimeOnly localNow)
    {
        var current = desk.Tokens.SingleOrDefault(t => t.OccupiesCounter);
        int now = Window.Minute(localNow);
        if (current == null) return now;
        var elapsed = current.StartedAtUtc is DateTime started ? Math.Max(0, (DateTime.UtcNow - started).TotalMinutes) : 0;
        return now + Math.Max(1, duration - (int)elapsed);
    }

    public bool OpenNow(Service service, Counter desk)
    {
        return !desk.Offline &&
        Windows(service, scope.Today, desk).Any(w => w.Start <= Window.Minute(scope.Now) && Window.Minute(scope.Now) < w.End);
    }
}
