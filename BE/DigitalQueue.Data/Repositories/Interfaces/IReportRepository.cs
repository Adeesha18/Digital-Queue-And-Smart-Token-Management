namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IReportRepository
{
    Task<List<double>> Recent(long service, CancellationToken ct);
    Task<Dictionary<TokenStatus, int>> Counts(ReportFilter filter, CancellationToken ct);
    Task<double?> ServiceMinutes(ReportFilter filter, CancellationToken ct);
    Task<double?> WaitMinutes(ReportFilter filter, CancellationToken ct);
}
