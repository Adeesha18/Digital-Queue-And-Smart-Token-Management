namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class CountersController(ICounterService service) : ControllerBase
{
    [HttpGet("api/staff/me/counters")]
    [Authorize(Roles = "Staff")]
    public Task<CounterInfo[]> Mine(CancellationToken ct) => service.Mine(ct);

    [HttpGet("api/services/{serviceId}/counters")]
    [Authorize(Policy = PermissionService.ReadQueue)]
    public Task<CounterInfo[]> List(long serviceId, CancellationToken ct) => service.List(serviceId, ct);

    [HttpPatch("api/counters/{counterId}/availability")]
    [Authorize(Policy = PermissionService.MoveTickets)]
    public Task<CounterInfo> Hours(long counterId, CounterHours input, CancellationToken ct) =>
        service.Hours(counterId, input, ct);

    [HttpPost("api/counters")]
    [Authorize(Policy = PermissionService.ManageCounters)]
    public Task<CounterInfo> Create(CounterRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpPut("api/counters/{counterId}")]
    [Authorize(Policy = PermissionService.ManageCounters)]
    public Task<CounterInfo> Update(long counterId, CounterRequest request, CancellationToken ct) => service.Update(counterId, request, ct);

    [HttpPatch("api/counters/{counterId}/status")]
    [Authorize(Policy = PermissionService.ManageCounters)]
    public Task<CounterInfo> Status(long counterId, StatusRequest request, CancellationToken ct) => service.Status(counterId, request, ct);

}
