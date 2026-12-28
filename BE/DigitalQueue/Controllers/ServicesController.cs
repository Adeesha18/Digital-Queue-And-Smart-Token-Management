namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class ServicesController(
    IServiceManagementService serviceManagement,
    IServiceQueryService serviceQueries) : ControllerBase
{
    [HttpGet(ApiRoutes.Services)]
    public Task<ServiceInfo[]> List(CancellationToken cancellationToken)
    {
        return serviceManagement.List(cancellationToken);
    }

    [HttpGet(ApiRoutes.BookingWindow)]
    public ActionResult<BookingWindowResponse> BookingWindow()
    {
        return serviceQueries.BookingWindow();
    }

    [HttpGet(ApiRoutes.Performance)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServicePerformance[]> Performance(CancellationToken cancellationToken)
    {
        return serviceQueries.Performance(cancellationToken);
    }

    [HttpGet(ApiRoutes.Providers)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<ProviderAvailability> Providers(
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        return serviceQueries.Providers(serviceId, date, cancellationToken);
    }

    [HttpPost(ApiRoutes.Capacity)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<CapacityResponse> Capacity(
        CapacityPreview input,
        CancellationToken cancellationToken)
    {
        return serviceQueries.Capacity(input, cancellationToken);
    }

    [HttpPost(ApiRoutes.Services)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Create(ServiceRequest request, CancellationToken cancellationToken)
    {
        return serviceManagement.Create(request, cancellationToken);
    }

    [HttpPut(ApiRoutes.Service)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Update(
        long serviceId,
        ServiceRequest request,
        CancellationToken cancellationToken)
    {
        return serviceManagement.Update(serviceId, request, cancellationToken);
    }

    [HttpPatch(ApiRoutes.ServiceStatus)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Status(
        long serviceId,
        StatusRequest request,
        CancellationToken cancellationToken)
    {
        return serviceManagement.Status(serviceId, request, cancellationToken);
    }

    [HttpGet(ApiRoutes.Availability)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Availability> Availability(
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        return serviceManagement.Availability(serviceId, date, cancellationToken);
    }
}
