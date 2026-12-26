namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ServicesController(IServiceManagementService service, ICounterRepository counters, ITokenRepository tokens, RequestScope scope) : ControllerBase
{
    [HttpGet("api/services")]

    public Task<ServiceInfo[]> List(CancellationToken ct) => service.List(ct);

    [HttpGet("api/services/booking-window")]
    [Authorize(Policy = PermissionService.BookTokens)]
    public IActionResult BookingWindow() => Ok(new { scope.Today });

    [HttpGet("api/services/{serviceId}/providers")]
    [Authorize(Policy = PermissionService.BookTokens)]
    public async Task<IActionResult> Providers(long serviceId, DateOnly date, CancellationToken ct)
    {
        var availability = await service.Availability(serviceId, date, ct);
        var desks = await counters.List(serviceId, null, ct);
        var slots = availability.IsOpen && availability.Remaining > 0 ? scope.Slots(date).ToArray() : [];
        var reserved = slots.Length > 0 ? (await tokens.Reserved(serviceId, date, ct)).ToHashSet() : [];
        return Ok(new
        {
            scope.Today, availability.Remaining, availability.IsOpen,
            Providers = desks.Where(c => c.IsActive).Select(c => new
            {
                c.CounterId, c.Name,
                Slots = slots.Where(time => !reserved.Contains((c.CounterId, time)))
            })
        });
    }

    [HttpPost("api/services")]
    [Authorize(Policy = PermissionService.ManageServices)]
    public Task<ServiceInfo> Create(ServiceRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpPut("api/services/{serviceId}")]
    [Authorize(Policy = PermissionService.ManageServices)]
    public Task<ServiceInfo> Update(long serviceId, ServiceRequest request, CancellationToken ct) => service.Update(serviceId, request, ct);

    [HttpPatch("api/services/{serviceId}/status")]
    [Authorize(Policy = PermissionService.ManageServices)]
    public Task<ServiceInfo> Status(long serviceId, StatusRequest request, CancellationToken ct) => service.Status(serviceId, request, ct);

    [HttpGet("api/services/{serviceId}/availability")]
    [Authorize(Policy = PermissionService.BookTokens)]
    public Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct) => service.Availability(serviceId, date, ct);

}
