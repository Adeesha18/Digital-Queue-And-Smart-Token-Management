namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class CountersController(ICounterService counterService) : ControllerBase
{
    [HttpGet(ApiRoutes.MyCounters)]
    [Authorize(Roles = nameof(UserRole.Staff))]
    public Task<CounterInfo[]> Mine(CancellationToken cancellationToken)
    {
        return counterService.Mine(cancellationToken);
    }

    [HttpGet(ApiRoutes.ServiceCounters)]
    [Authorize(Policy = Policies.ReadQueue)]
    public Task<CounterInfo[]> List(long serviceId, CancellationToken cancellationToken)
    {
        return counterService.List(serviceId, cancellationToken);
    }

    [HttpPatch(ApiRoutes.CounterAvailability)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<CounterInfo> Hours(
        long counterId,
        CounterHours input,
        CancellationToken cancellationToken)
    {
        return counterService.Hours(counterId, input, cancellationToken);
    }

    [HttpPost(ApiRoutes.Counters)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Create(CounterRequest request, CancellationToken cancellationToken)
    {
        return counterService.Create(request, cancellationToken);
    }

    [HttpPut(ApiRoutes.Counter)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Update(
        long counterId,
        CounterRequest request,
        CancellationToken cancellationToken)
    {
        return counterService.Update(counterId, request, cancellationToken);
    }

    [HttpPatch(ApiRoutes.CounterStatus)]
    [Authorize(Policy = Policies.ManageCounters)]
    public Task<CounterInfo> Status(
        long counterId,
        StatusRequest request,
        CancellationToken cancellationToken)
    {
        return counterService.Status(counterId, request, cancellationToken);
    }
}
