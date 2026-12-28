namespace DigitalQueue.Services.Interfaces;

public interface IReportService
{
    Task<DailyReport> Daily(DailyReportQuery query, CancellationToken ct);
}
