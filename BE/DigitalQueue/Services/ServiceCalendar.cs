namespace DigitalQueue.Services;

// Minute offsets from local midnight. Half-open intervals never wrap into tomorrow.
public readonly record struct Window(int Start, int End)
{
    public static int Minute(TimeOnly time) => time.Hour * 60 + time.Minute;
    public static TimeOnly Clock(int minute) => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(minute));
    public int Length => End - Start;

    public static void Validate(TimeOnly open, TimeOnly close, List<ServiceBreak> breaks)
    {
        Require(open < close && WholeMinute(open) && WholeMinute(close), "Check opening and closing times.", 400);
        Require(breaks != null && breaks.All(b => b != null && !string.IsNullOrWhiteSpace(b.Name) && b.Name.Length <= 80),
            "Name every break.", 400);
        var cursor = open;
        foreach (var b in breaks!.OrderBy(b => b.Start))
        {
            Require(cursor <= b.Start && b.Start < b.End && b.End <= close && WholeMinute(b.Start) && WholeMinute(b.End),
                "Breaks must be within hours and cannot overlap.", 400);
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
public readonly record struct EffectiveSchedule(bool IsOpen, TimeOnly Opens, TimeOnly Closes, List<ServiceBreak> Breaks);

public sealed class ServiceCalendar(RequestScope scope)
{
    public const int MinimumSamplesForActualAverage = 5;

    public int Duration(Service service)
    {
        Require(service.EstimatedDurationMinutes > 0,
            "Service does not have a configured average duration.", 409);
        return service.EstimatedDurationMinutes;
    }

    public int EffectiveDuration(Service service, IEnumerable<double> samples)
    {
        var valid = samples.Where(m => m > 0).ToArray();
        return valid.Length >= MinimumSamplesForActualAverage
            ? (int)Math.Ceiling(valid.Average())
            : Duration(service);
    }

    public OrganizationHoliday? Holiday(DateOnly date) =>
        scope.Organization.Holidays.FirstOrDefault(h => h.Date == date);

    public DayHours OrgDay(byte day)
    {
        var org = scope.Organization;
        var row = org.WorkingDays.SingleOrDefault(w => w.DayOfWeek == day);
        return row != null ? new(row.IsOpen, row.Opens, row.Closes) : new(false, org.Opens, org.Closes);
    }

    public EffectiveSchedule ServiceDay(Service service, byte day)
    {
        var orgDay = OrgDay(day);
        if (!orgDay.IsOpen) return new(false, orgDay.Opens, orgDay.Closes, []);
        var row = service.Schedule.SingleOrDefault(s => s.DayOfWeek == day);
        if (service.InheritOrganizationHours)
            return new(true, orgDay.Opens, orgDay.Closes, row?.Breaks ?? []);
        if (row == null || !row.IsOpen) return new(false, orgDay.Opens, orgDay.Closes, []);
        var opens = row.Opens > orgDay.Opens ? row.Opens : orgDay.Opens;
        var closes = row.Closes < orgDay.Closes ? row.Closes : orgDay.Closes;
        return opens < closes
            ? new(true, opens, closes, row.Breaks)
            : new(false, orgDay.Opens, orgDay.Closes, []);
    }

    public string? ClosureReason(Service service, DateOnly date)
    {
        if (!service.IsActive) return "This service is currently disabled.";
        if (Holiday(date) is OrganizationHoliday holiday)
            return $"Closed for {holiday.Name} holiday.";
        if (!OrgDay((byte)date.DayOfWeek).IsOpen)
            return $"Organization is closed on {date.DayOfWeek}s.";
        if (!ServiceDay(service, (byte)date.DayOfWeek).IsOpen)
            return $"{service.Name} is closed on {date.DayOfWeek}s.";
        return null;
    }

    public Window[] Windows(Service service, DateOnly date, Counter? desk = null)
    {
        if (Holiday(date) != null) return [];
        var effective = ServiceDay(service, (byte)date.DayOfWeek);
        if (!effective.IsOpen) return [];
        return Intervals(effective.Opens, effective.Closes, effective.Breaks, desk);
    }

    public static Window[] Intervals(TimeOnly opens, TimeOnly closes, List<ServiceBreak> breaks, Counter? desk)
    {
        var open = desk?.Opens is TimeOnly start && start > opens ? start : opens;
        var close = desk?.Closes is TimeOnly end && end < closes ? end : closes;
        if (open >= close) return [];
        return Window.Split(open, close, breaks.Concat(desk?.Breaks ?? [])).ToArray();
    }

    public IEnumerable<TimeOnly> Slots(Service service, DateOnly date, Counter desk, bool existing = false)
    {
        if (!existing && (!service.Appointments || !scope.Organization.Appointments ||
            (date == scope.Today && desk.Offline))) yield break;
        int duration = Duration(service);
        foreach (var window in Windows(service, date, desk))
            for (int minute = window.Start; minute + duration <= window.End; minute += duration)
                if (existing || date > scope.Today || Window.Clock(minute) > scope.Now)
                    yield return Window.Clock(minute);
    }

    public void ValidateCounter(Service service, Counter desk)
    {
        int duration = Duration(service);
        for (byte day = 0; day < 7; day++)
        {
            var effective = ServiceDay(service, day);
            if (!effective.IsOpen) continue;
            if (desk.Opens is TimeOnly open && desk.Closes is TimeOnly close)
            {
                Require(open >= effective.Opens && close <= effective.Closes,
                    $"Counter hours on {(DayOfWeek)day} must be within service hours ({effective.Opens:HH\\:mm}–{effective.Closes:HH\\:mm}).", 400);
            }
            Require(Intervals(effective.Opens, effective.Closes, effective.Breaks, desk).Any(w => w.Length >= duration),
                $"Counter hours must allow at least one service on {(DayOfWeek)day}.");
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

    public bool OpenNow(Service service, Counter desk) => !desk.Offline &&
        Windows(service, scope.Today, desk).Any(w => w.Start <= Window.Minute(scope.Now) && Window.Minute(scope.Now) < w.End);
}
