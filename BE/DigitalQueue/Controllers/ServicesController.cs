namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ServicesController(IServiceManagementService service) : ControllerBase
{
    [HttpGet("api/services")]

    public Task<ServiceInfo[]> List(CancellationToken ct) => service.List(ct);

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
