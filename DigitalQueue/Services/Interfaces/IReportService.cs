namespace DigitalQueue.Services.Interfaces;

public interface IReportService
{
    Task<DailyReport> Daily(DateOnly date, long? serviceId, long? counterId, CancellationToken ct);
}
