namespace DigitalQueue.Data.Repositories;

public sealed class QueueRepository(DigitalQueueDbContext db) : IQueueRepository
{
    public Task<List<Token>> Due(DateOnly date, long? service, long? user, long? staff, CancellationToken ct)
    {
        var query = db.Tokens
            .Where(x => x.BookingDate == date && x.Status == TokenStatus.Booked && x.Service.IsActive);
        if (service != null)
            query = query
            .Where(x => x.ServiceId == service);
        if (user != null)
            query = query
            .Where(x => x.UserId == user);
        if (staff != null)
            query = query
            .Where(x => db.StaffCounterAssignments.Any(a => a.StaffUserId == staff && a.IsActive && a.Counter.IsActive && a.Counter.ServiceId == x.ServiceId));
        return query
            .OrderBy(x => x.TokenNumber)
            .ToListAsync(ct);
    }

    public Task Save(CancellationToken ct)
    {
        return db.SaveChangesAsync(ct);
    }

    public Task<List<Token>> Daily(long? staff, long service, DateOnly date, int page, CancellationToken ct)
    {
        return db.Tokens.Include(x => x.Provider)
            .Where(x => x.ServiceId == service && x.BookingDate == date)
            .Where(x => staff == null || x.ProviderId == null || db.StaffCounterAssignments.Any(a => a.CounterId == x.ProviderId && a.StaffUserId == staff && a.IsActive && a.Counter.IsActive))
            .OrderBy(x => x.TokenNumber)
            .Skip((page - 1) * Limits.PageSize)
            .Take(Limits.PageSize)
            .ToListAsync(ct);
    }

    public Task<Token?> Next(long counter, long service, DateOnly date, CancellationToken ct)
    {
        return Waiting(service, date)
            .Where(x => x.ProviderId == null || x.ProviderId == counter)
            .OrderBy(x => x.TokenNumber)
            .FirstOrDefaultAsync(ct);
    }

    public Task<List<long?>> Ahead(Token token, CancellationToken ct) =>
        EligibleWaiting(token.ServiceId, token.BookingDate)
            .Where(x => x.TokenNumber < token.TokenNumber)
            .OrderBy(x => x.TokenNumber)
            .Select(x => x.ProviderId)
            .ToListAsync(ct);

    public Task<List<long?>> WaitingQueue(long service, DateOnly date, CancellationToken ct) =>
        EligibleWaiting(service, date)
            .OrderBy(x => x.TokenNumber)
            .Select(x => x.ProviderId)
            .ToListAsync(ct);

    public Task<Dictionary<long, int>> WaitingCounts(DateOnly date, CancellationToken ct) =>
        db.Tokens
            .Where(x => x.BookingDate == date && x.Status == TokenStatus.Waiting)
            .GroupBy(x => x.ServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ServiceId, x => x.Count, ct);

    private IQueryable<Token> EligibleWaiting(long service, DateOnly date) =>
        Waiting(service, date)
            .Where(x => x.ProviderId == null || db.Counters.Any(c => c.IsActive &&
                c.ServiceId == service && c.CounterId == x.ProviderId));

    private IQueryable<Token> Waiting(long service, DateOnly date) => db.Tokens
            .Where(x => x.ServiceId == service && x.BookingDate == date && x.Status == TokenStatus.Waiting);
}
