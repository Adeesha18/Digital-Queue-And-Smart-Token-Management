namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ServicesController(IServiceManagementService service, ICounterRepository counters, ITokenRepository tokens, RequestScope scope, IServiceRepository catalog, ServiceCalendar calendar) : ControllerBase
{
    [HttpGet("api/services")]

    public Task<ServiceInfo[]> List(CancellationToken ct) => service.List(ct);

    [HttpGet("api/services/booking-window")]
    public IActionResult BookingWindow() => Ok(new { scope.Today, scope.LastDate });

    [HttpGet("api/services/{serviceId}/providers")]
    [Authorize(Policy = PermissionService.BookTokens)]
    public async Task<IActionResult> Providers(long serviceId, DateOnly date, CancellationToken ct)
    {
        var availability = await service.Availability(serviceId, date, ct);
        var desks = await counters.List(serviceId, null, ct);
        var item = Found(await catalog.Find(serviceId, ct));
        var available = availability.IsOpen && availability.Remaining > 0 && item.Appointments && scope.Organization.Appointments;
        var reserved = (await tokens.Reserved(serviceId, date, ct)).ToHashSet();
        return Ok(new
        {
            scope.Today, availability.Remaining, availability.IsOpen,
            Providers = desks.Where(c => available && c.IsActive && (date != scope.Today || !c.Offline)).Select(c => new
            {
                c.CounterId, c.Name,
                Slots = calendar.Slots(item, date, c).Where(time => !reserved.Contains((c.CounterId, time)))
            })
        });
    }

    public record Preview(Hours Hours, [Range(1, 1440)] int Minutes, long? ServiceId);

    [HttpPost("api/services/capacity")]
    [Authorize(Policy = PermissionService.ManageServices)]
    public async Task<IActionResult> Capacity(Preview input, CancellationToken ct)
    {
        var day = input.Hours;
        Window.Validate(day.Opens, day.Closes, day.Breaks);
        var windows = ServiceCalendar.Intervals(day.Opens, day.Closes, day.Breaks, null);
        int working = windows.Sum(w => w.Length);
        int? total = null;
        if (input.ServiceId is long id)
            total = (await counters.List(id, null, ct)).Where(c => c.IsActive && !c.Offline)
                .Sum(c => ServiceCalendar.Intervals(day.Opens, day.Closes, day.Breaks, c).Sum(w => w.Length / input.Minutes));
        return Ok(new { working, BreakMinutes = (day.Closes - day.Opens).TotalMinutes - working,
            Capacity = windows.Sum(w => w.Length / input.Minutes), total });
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
