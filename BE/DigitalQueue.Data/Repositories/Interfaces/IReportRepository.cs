namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IReportRepository
{
    Task<List<double>> Recent(long service, CancellationToken ct);
    Task<Dictionary<TokenStatus, int>> Counts(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct);
    Task<double?> ServiceMinutes(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct);
    Task<double?> WaitMinutes(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct);
}
