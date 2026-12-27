namespace DigitalQueue.Services;

public sealed class TicketTracker(IServiceRepository services, ICounterRepository counters, IQueueRepository queue,
    IReportRepository reports, ServiceCalendar calendar, RequestScope scope)
{
    public async Task<Tracking> Snapshot(Token token, CancellationToken ct)
    {
        var service = Found(await services.Find(token.ServiceId, ct));
        var desks = await counters.List(token.ServiceId, null, ct);
        var date = token.BookingDate;
        var today = date == scope.Today;
        var hours = service.Schedule.SingleOrDefault(s => s.DayOfWeek == (int)date.DayOfWeek && s.IsOpen);
        bool Eligible(long? provider) => token.ProviderId == null || provider == null || provider == token.ProviderId;
        var serving = desks.Where(d => today && token.IsActiveBooking && Eligible(d.CounterId)).SelectMany(d => d.Tokens
            .Where(t => t.OccupiesCounter).Select(t => new Serving(d.Name, t.DisplayToken ?? t.TokenNumber.ToString(), t.Status))).ToArray();

        int? ahead = null, wait = null;
        TimeOnly? start = null;
        string? notice = null;
        if (today && token.Status == TokenStatus.Waiting)
        {
            var earlier = await queue.Ahead(token, ct);
            ahead = earlier.Count(Eligible);
            var samples = (await reports.Recent(token.ServiceId, ct)).Where(m => m > 0).ToArray();
            int duration = samples.Length >= 5 ? (int)Math.Ceiling(samples.Average()) : calendar.Duration(service);
            var lanes = desks.Where(c => c.IsActive && !c.Offline)
                .Select(c => new Lane(c.CounterId, calendar.Windows(service, date, c), ReadyAt(c, duration))).ToArray();
            var minute = WaitingTimeEstimator.Start(lanes, earlier, token.ProviderId, duration);
            if (minute.HasValue)
            {
                start = Window.Clock(minute.Value);
                wait = minute.Value - Window.Minute(scope.Now);
                if (!desks.Any(d => d.IsActive && Eligible(d.CounterId) && calendar.OpenNow(service, d)))
                    notice = "Service paused or not yet open. Estimate includes scheduled breaks.";
            }
            else notice = !lanes.Any(l => Eligible(l.Id)) ? "No counter online. Estimate unavailable."
                : "Not enough working time left today. Please check with staff.";
        }
        var counter = desks.Find(c => c.CounterId == token.CounterId);
        if (counter == null && token.CounterId is long id) counter = await counters.Find(id, ct);
        return new(Describe(token), ahead + 1, ahead, wait,
            token.IssuedOrganizationName ?? scope.Organization.Name, token.IssuedServiceName ?? service.Name,
            counter?.Name, serving, DateTime.UtcNow, start,
            hours?.Opens, hours?.Closes, hours?.Breaks.Where(b => today && b.End > scope.Now).OrderBy(b => b.Start).FirstOrDefault(), notice);
    }

    private int ReadyAt(Counter desk, int duration)
    {
        var current = desk.Tokens.SingleOrDefault(t => t.OccupiesCounter);
        int now = Window.Minute(scope.Now);
        if (current == null) return now;
        var elapsed = current.StartedAtUtc is DateTime started ? Math.Max(0, (DateTime.UtcNow - started).TotalMinutes) : 0;
        return now + Math.Max(1, duration - (int)elapsed);
    }
}
