namespace DigitalQueue.Services;

public sealed class CounterService(
    ICounterRepository counters,
    IServiceRepository services,
    RequestScope scope,
    ISettingsRepository settingsRepository,
    SettingsStore store,
    ServiceCalendar calendar) : ICounterService
{
    public async Task<CounterInfo[]> Mine(CancellationToken ct)
    {
        return (await counters.List(null, scope.Id, ct)).Select(Info).ToArray();
    }

    public async Task<CounterInfo[]> List(long serviceId, CancellationToken ct)
    {
        await scope.CheckAccess(serviceId, null, ct);
        return (await counters.List(serviceId, scope.Staff, ct)).Select(Info).ToArray();
    }

    public Task<CounterInfo> Create(CounterRequest request, CancellationToken ct)
    {
        return Configure(new Counter { IsActive = true }, new CounterUpdate(Request: request), ct);
    }

    public async Task<CounterInfo> Update(long counterId, CounterRequest request, CancellationToken ct)
    {
        return await Configure(Found(await counters.Find(counterId, ct)), new CounterUpdate(Request: request), ct);
    }

    public async Task<CounterInfo> Status(long counterId, StatusRequest request, CancellationToken ct)
    {
        return await Configure(Found(await counters.Find(counterId, ct)), new CounterUpdate(IsActive: request.IsActive), ct);
    }

    public async Task<CounterInfo> Hours(long id, CounterHours input, CancellationToken ct)
    {
        var desk = Found(await counters.Find(id, ct));
        await scope.CheckAccess(desk.ServiceId, id, ct);
        var before = Info(desk);
        SettingsStore.CheckVersion(desk.Version, input.Version);
        Require(!desk.Tokens.Any(t => t.OccupiesCounter), Messages.FinishCurrentTicket);
        var service = Found(await services.Find(desk.ServiceId, ct));
        var hoursChanged = input.Opens != desk.Opens || input.Closes != desk.Closes || !input.Breaks.SequenceEqual(desk.Breaks);
        if (!scope.Admin)
            Allowed(!hoursChanged);
        Require(input.Opens.HasValue == input.Closes.HasValue, Messages.CounterHoursPair, StatusCodes.Status400BadRequest);
        if (hoursChanged)
            Window.Validate(input.Opens ?? TimeOnly.MinValue, input.Closes ?? CalendarRules.LastMinute, input.Breaks);
        desk.Offline = input.Offline;
        desk.Opens = input.Opens;
        desk.Closes = input.Closes;
        desk.Breaks = input.Breaks;
        if (hoursChanged)
            await store.ProtectAppointments(service, ct, desk);
        settingsRepository.Touch(desk);
        await counters.Save(desk, ct);
        await store.Audit(new SettingsAudit(string.Format(AuditLabels.Counter, id), before, Info(desk)), ct);
        return Info(desk);
    }

    private static CounterInfo Info(Counter c)
    {
        var t = c.Tokens.SingleOrDefault(x => x.OccupiesCounter);
        return new CounterInfo
        {
            CounterId = c.CounterId,
            Name = c.Name,
            ServiceId = c.ServiceId,
            IsActive = c.IsActive,
            CurrentTokenId = t?.TokenId,
            CurrentNumber = t?.TokenNumber,
            CurrentDate = t?.BookingDate,
            Offline = c.Offline,
            Opens = c.Opens,
            Closes = c.Closes,
            Breaks = [.. c.Breaks],
            Version = c.Version
        };
    }

    private async Task<CounterInfo> Configure(Counter c, CounterUpdate update, CancellationToken ct)
    {
        var (request, active) = update;
        var before = Info(c);
        if (c.CounterId != 0)
        {
            Require(!await counters.Busy([c.CounterId], ct), Messages.CounterBusy);
            if (active == false || (request != null && request.ServiceId != c.ServiceId))
                Require(!await counters.HasUpcomingAppointments(c.CounterId, scope.Today, ct), Messages.ActiveAppointments);
        }
        if (request != null)
        {
            var target = Found(await services.Find(request.ServiceId, ct));
            Require(target.IsActive, Messages.ServiceInactive);
            calendar.ValidateCounter(target, c);
            c.Name = request.Name.Trim();
            c.ServiceId = request.ServiceId;
        }
        c.IsActive = active ?? c.IsActive;
        await counters.Save(c, ct);
        await store.Audit(new SettingsAudit(string.Format(AuditLabels.Counter, c.CounterId), before, Info(c)), ct);
        return Info(c);
    }
}
