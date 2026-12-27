namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ReportsController(IReportService service) : ControllerBase
{
    [HttpGet(ApiRoutes.DailyReport)]
    [Authorize(Policy = Policies.ReadReports)]
    public Task<DailyReport> Daily(DateOnly date, long? serviceId, long? counterId, CancellationToken ct) => service.Daily(date, serviceId, counterId, ct);

}
