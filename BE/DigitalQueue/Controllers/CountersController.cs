namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class CountersController(ICounterService service) : ControllerBase
{
    [HttpGet(ApiRoutes.MyCounters)]
    [Authorize(Roles = nameof(UserRole.Staff))]
    public Task<CounterInfo[]> Mine(CancellationToken ct) => service.Mine(ct);

    [HttpGet(ApiRoutes.ServiceCounters)]
    [Authorize(Policy = Policies.ReadQueue)]
    public Task<CounterInfo[]> List(long serviceId, CancellationToken ct) => service.List(serviceId, ct);

    [HttpPatch(ApiRoutes.CounterAvailability)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<CounterInfo> Hours(long counterId, CounterHours input, CancellationToken ct) =>
        service.Hours(counterId, input, ct);

    [HttpPost(ApiRoutes.Counters)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Create(CounterRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpPut(ApiRoutes.Counter)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Update(long counterId, CounterRequest request, CancellationToken ct) => service.Update(counterId, request, ct);

    [HttpPatch(ApiRoutes.CounterStatus)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Status(long counterId, StatusRequest request, CancellationToken ct) => service.Status(counterId, request, ct);

}
