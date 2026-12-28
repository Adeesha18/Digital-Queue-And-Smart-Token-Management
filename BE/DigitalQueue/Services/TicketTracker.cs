namespace DigitalQueue.Services;

public sealed class TicketTracker(
    IServiceRepository services,
    ICounterRepository counters,
    IQueueRepository queue,
    IReportRepository reports,
    ServiceCalendar calendar,
    RequestScope scope)
{
    public async Task<Tracking> Snapshot(Token token, CancellationToken ct)
    {
        var service = Found(await services.Find(token.ServiceId, ct));
        var desks = await counters.List(token.ServiceId, null, ct);
        var date = token.BookingDate;
        var today = date == scope.Today;
        var effective = calendar.ServiceDay(service, (byte)date.DayOfWeek);
        var holiday = calendar.Holiday(date);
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
            var samples = await reports.Recent(token.ServiceId, ct);
            int duration = calendar.EffectiveDuration(service, samples);
            var lanes = desks.Where(c => c.IsActive && !c.Offline)
                .Select(c => new Lane(c.CounterId, calendar.Windows(service, date, c), ServiceCalendar.ReadyAt(c, duration, scope.Now))).ToArray();
            var minute = WaitingTimeEstimator.Start(lanes, new WaitingDemand(earlier, token.ProviderId), duration);
            if (minute.HasValue)
            {
                start = Window.Clock(minute.Value);
                wait = minute.Value - Window.Minute(scope.Now);
                if (!desks.Any(d => d.IsActive && Eligible(d.CounterId) && calendar.OpenNow(service, d)))
                    notice = Messages.ServicePaused;
            }
            else notice = holiday != null ? string.Format(Messages.HolidayClosure, holiday.Name)
                : !lanes.Any(l => Eligible(l.Id)) ? Messages.NoCounterOnline
                : Messages.InsufficientTimeToday;
        }
        var counter = desks.Find(c => c.CounterId == token.CounterId);
        if (counter == null && token.CounterId is long id) counter = await counters.Find(id, ct);
        var isOpenDay = holiday == null && effective.IsOpen;
        return new Tracking
        {
            Token = Describe(token),
            Position = ahead + 1,
            CustomersAhead = ahead,
            ApproximateMinutes = wait,
            OrganizationName = token.IssuedOrganizationName ?? scope.Organization.Name,
            ServiceName = token.IssuedServiceName ?? service.Name,
            CounterName = counter?.Name,
            CurrentlyServing = serving,
            LastUpdatedUtc = DateTime.UtcNow,
            EstimatedStart = start,
            Opens = isOpenDay ? effective.Opens : null,
            Closes = isOpenDay ? effective.Closes : null,
            NextBreak = isOpenDay ? effective.Breaks.Where(b => today && b.End > scope.Now).OrderBy(b => b.Start).FirstOrDefault() : null,
            Notice = notice
        };
    }
}
