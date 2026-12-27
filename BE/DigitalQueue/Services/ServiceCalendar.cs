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

public sealed class ServiceCalendar(RequestScope scope)
{
    public int Duration(Service service) => service.EstimatedDurationMinutes ?? scope.Organization.DefaultMinutes;
    public Window[] Windows(Service service, DateOnly date, Counter? desk = null)
    {
        var row = service.Schedule.SingleOrDefault(s => s.IsOpen && s.DayOfWeek == (int)date.DayOfWeek);
        if (row == null || scope.Organization.Holidays.Contains(date)) return [];
        return Intervals(row.Opens, row.Closes, row.Breaks, desk);
    }

    public static Window[] Intervals(TimeOnly opens, TimeOnly closes, List<ServiceBreak> breaks, Counter? desk)
    {
        var open = desk?.Opens is TimeOnly start && start > opens ? start : opens;
        var close = desk?.Closes is TimeOnly end && end < closes ? end : closes;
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
        Require(service.Schedule.Where(s => s.IsOpen).All(s =>
            Intervals(s.Opens, s.Closes, s.Breaks, desk).Any(w => w.Length >= Duration(service))),
            "Counter hours must allow at least one service on each open day.");
    }

    public bool OpenNow(Service service, Counter desk) => !desk.Offline &&
        Windows(service, scope.Today, desk).Any(w => w.Start <= Window.Minute(scope.Now) && Window.Minute(scope.Now) < w.End);
}
