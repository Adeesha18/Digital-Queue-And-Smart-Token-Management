namespace DigitalQueue.Services;

public sealed class ReportService(IReportRepository reports, RequestScope scope, ICounterRepository counters) : IReportService
{
    public async Task<DailyReport> Daily(DateOnly date, long? serviceId, long? counterId, CancellationToken ct)
    {
        Require(date != default, Messages.DateRequired, StatusCodes.Status400BadRequest);
        if (serviceId != null)
            await scope.CheckAccess(serviceId.Value, counterId, ct);
        else if (counterId != null && scope.Staff != null)
            await scope.CheckAccess(Found(await counters.Find(counterId.Value, ct)).ServiceId, counterId, ct);
        if (date == scope.Today)
            await scope.Activate(serviceId, ct);
        var counts = await reports.Counts(date, serviceId, counterId, scope.Staff, ct);
        foreach (var state in Enum.GetValues<TokenStatus>())
            counts.TryAdd(state, 0);
        return new(date, serviceId, counterId, counterId != null, counts.Values.Sum(), counts, await reports.ServiceMinutes(date, serviceId, counterId, scope.Staff, ct), await reports.WaitMinutes(date, serviceId, counterId, scope.Staff, ct));
    }


}
