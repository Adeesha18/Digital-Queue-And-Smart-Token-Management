namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ReportsController(IReportService service) : ControllerBase
{
    [HttpGet("api/reports/daily")]
    [Authorize(Roles = "Staff,Admin")]
    public Task<DailyReport> Daily(DateOnly date, long? serviceId, long? counterId, CancellationToken ct) => service.Daily(date, serviceId, counterId, ct);

}
