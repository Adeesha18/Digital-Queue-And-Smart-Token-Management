namespace DigitalQueue.Data.Repositories;

public sealed class ReportRepository(DigitalQueueDbContext db) : IReportRepository
{
    public Task<List<double>> Recent(long service, CancellationToken ct)
    {
        return db.Tokens
            .Where(x => x.ServiceId == service && x.Status == TokenStatus.Completed && x.CompletedAtUtc > x.StartedAtUtc)
            .OrderByDescending(x => x.CompletedAtUtc)
            .Take(CalendarRules.HistorySize)
            .Select(x => EF.Functions.DateDiffSecond(x.StartedAtUtc!.Value, x.CompletedAtUtc!.Value) / (double)CalendarRules.SecondsPerMinute)
            .ToListAsync(ct);
    }

    public Task<Dictionary<TokenStatus, int>> Counts(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct)
    {
        return Scope(date, service, counter, staff)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
    }

    public Task<double?> ServiceMinutes(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct)
    {
        return Scope(date, service, counter, staff)
            .Where(x => x.Status == TokenStatus.Completed && x.CompletedAtUtc >= x.StartedAtUtc)
            .AverageAsync(x => EF.Functions.DateDiffSecond(x.StartedAtUtc, x.CompletedAtUtc) / (double)CalendarRules.SecondsPerMinute, ct);
    }

    public Task<double?> WaitMinutes(DateOnly date, long? service, long? counter, long? staff, CancellationToken ct)
    {
        return Scope(date, service, counter, staff)
            .SelectMany(x => x.History)
            .Where(h => h.NewStatus == TokenStatus.Waiting && h.Token.CalledAtUtc >= h.ChangedAtUtc)
            .AverageAsync(h => EF.Functions.DateDiffSecond(h.ChangedAtUtc, h.Token.CalledAtUtc) / (double)CalendarRules.SecondsPerMinute, ct);
    }

    private IQueryable<Token> Scope(DateOnly date, long? service, long? counter, long? staff)
    {
        var query = db.Tokens
            .Where(x => x.BookingDate == date);
        if (service != null)
            query = query
            .Where(x => x.ServiceId == service);
        if (counter != null)
            query = query
            .Where(x => x.CounterId == counter);
        if (staff != null)
            query = query
            .Where(x => db.StaffCounterAssignments.Any(a => a.IsActive && a.StaffUserId == staff && a.Counter.IsActive && a.Counter.ServiceId == x.ServiceId && (x.ProviderId == null || a.CounterId == x.ProviderId) && (counter == null || a.CounterId == counter)));
        return query;
    }
}
