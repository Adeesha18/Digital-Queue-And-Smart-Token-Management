namespace DigitalQueue.Services;

public sealed class ReportService(
    IReportRepository reports,
    RequestScope scope,
    ICounterRepository counters) : IReportService
{
    public async Task<DailyReport> Daily(DailyReportQuery query, CancellationToken ct)
    {
        var (date, serviceId, counterId) = query;
        Require(date != default, Messages.DateRequired, StatusCodes.Status400BadRequest);
        if (serviceId != null)
            await scope.CheckAccess(serviceId.Value, counterId, ct);
        else if (counterId != null && scope.Staff != null)
            await scope.CheckAccess(Found(await counters.Find(counterId.Value, ct)).ServiceId, counterId, ct);
        if (date == scope.Today)
            await scope.Activate(serviceId, ct);
        var filter = new ReportFilter(query, scope.Staff);
        var counts = await reports.Counts(filter, ct);
        foreach (var state in Enum.GetValues<TokenStatus>())
            counts.TryAdd(state, 0);
        return new DailyReport
        {
            Date = date,
            ServiceId = serviceId,
            CounterId = counterId,
            ExcludesUnassigned = counterId != null,
            TotalIssued = counts.Values.Sum(),
            Counts = counts,
            AverageServiceMinutes = await reports.ServiceMinutes(filter, ct),
            AverageWaitingMinutes = await reports.WaitMinutes(filter, ct)
        };
    }
}
