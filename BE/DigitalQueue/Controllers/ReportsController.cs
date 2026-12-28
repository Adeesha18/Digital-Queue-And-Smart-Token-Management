namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet(ApiRoutes.DailyReport)]
    [Authorize(Policy = Policies.ReadReports)]
    public Task<DailyReport> Daily(
        [FromQuery] DailyReportQuery query,
        CancellationToken cancellationToken)
    {
        return reportService.Daily(query, cancellationToken);
    }
}
