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

    public Task<Dictionary<TokenStatus, int>> Counts(ReportFilter filter, CancellationToken ct)
    {
        return Scope(filter)
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
    }

    public Task<double?> ServiceMinutes(ReportFilter filter, CancellationToken ct)
    {
        return Scope(filter)
            .Where(x => x.Status == TokenStatus.Completed && x.CompletedAtUtc >= x.StartedAtUtc)
            .AverageAsync(x => EF.Functions.DateDiffSecond(x.StartedAtUtc, x.CompletedAtUtc) / (double)CalendarRules.SecondsPerMinute, ct);
    }

    public Task<double?> WaitMinutes(ReportFilter filter, CancellationToken ct)
    {
        return Scope(filter)
            .SelectMany(x => x.History)
            .Where(h => h.NewStatus == TokenStatus.Waiting && h.Token.CalledAtUtc >= h.ChangedAtUtc)
            .AverageAsync(h => EF.Functions.DateDiffSecond(h.ChangedAtUtc, h.Token.CalledAtUtc) / (double)CalendarRules.SecondsPerMinute, ct);
    }

    private IQueryable<Token> Scope(ReportFilter filter)
    {
        var request = filter.Query;
        var query = db.Tokens.Where(token => token.BookingDate == request.Date);
        if (request.ServiceId != null)
        {
            query = query.Where(token => token.ServiceId == request.ServiceId);
        }

        if (request.CounterId != null)
        {
            query = query.Where(token => token.CounterId == request.CounterId);
        }

        if (filter.StaffId != null)
        {
            query = query.Where(token => db.StaffCounterAssignments.Any(assignment =>
                assignment.IsActive && assignment.StaffUserId == filter.StaffId
                && assignment.Counter.IsActive && assignment.Counter.ServiceId == token.ServiceId
                && (token.ProviderId == null || assignment.CounterId == token.ProviderId)
                && (request.CounterId == null || assignment.CounterId == request.CounterId)));
        }

        return query;
    }
}
