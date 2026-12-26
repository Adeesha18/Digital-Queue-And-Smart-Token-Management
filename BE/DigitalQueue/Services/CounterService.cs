namespace DigitalQueue.Services;

public sealed class CounterService(ICounterRepository counters, IServiceRepository services, RequestScope scope) : ICounterService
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
        return Configure(new Counter { IsActive = true }, request, null, ct);
    }

    public async Task<CounterInfo> Update(long counterId, CounterRequest request, CancellationToken ct)
    {
        return await Configure(Found(await counters.Find(counterId, ct)), request, null, ct);
    }

    public async Task<CounterInfo> Status(long counterId, StatusRequest request, CancellationToken ct)
    {
        return await Configure(Found(await counters.Find(counterId, ct)), null, request.IsActive, ct);
    }

    private static CounterInfo Info(Counter c)
    {
        var t = c.Tokens.SingleOrDefault(x => x.OccupiesCounter);
        return new(c.CounterId, c.Name, c.ServiceId, c.IsActive, t?.TokenId, t?.TokenNumber, t?.BookingDate);
    }
    private async Task<CounterInfo> Configure(Counter c, CounterRequest? request, bool? active, CancellationToken ct)
    {
        if (c.CounterId != 0)
        {
            Require(!await counters.Busy([c.CounterId], ct), "Counter busy.");
            if (active == false || (request != null && request.ServiceId != c.ServiceId))
                Require(!await counters.HasUpcomingAppointments(c.CounterId, scope.Today, ct), "Counter has active appointments.");
        }
        if (request != null)
        {
            Require(Found(await services.Find(request.ServiceId, ct)).IsActive, "Service inactive.");
            c.Name = request.Name.Trim();
            c.ServiceId = request.ServiceId;
        }
        c.IsActive = active ?? c.IsActive;
        await counters.Save(c, ct);
        return Info(c);
    }
}
