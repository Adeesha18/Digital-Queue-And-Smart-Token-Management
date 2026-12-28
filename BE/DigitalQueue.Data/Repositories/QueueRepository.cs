namespace DigitalQueue.Data.Repositories;

public sealed class QueueRepository(DigitalQueueDbContext db) : IQueueRepository
{
    public Task<List<Token>> Due(DueBookingsQuery filter, CancellationToken ct)
    {
        var query = db.Tokens
            .Where(x => x.BookingDate == filter.Date && x.Status == TokenStatus.Booked && x.Service.IsActive);
        if (filter.ServiceId != null)
            query = query
            .Where(x => x.ServiceId == filter.ServiceId);
        if (filter.UserId != null)
            query = query
            .Where(x => x.UserId == filter.UserId);
        if (filter.StaffId != null)
            query = query
            .Where(x => db.StaffCounterAssignments.Any(a => a.StaffUserId == filter.StaffId && a.IsActive && a.Counter.IsActive && a.Counter.ServiceId == x.ServiceId));
        return query
            .OrderBy(x => x.TokenNumber)
            .ToListAsync(ct);
    }

    public Task Save(CancellationToken ct)
    {
        return db.SaveChangesAsync(ct);
    }

    public Task<List<Token>> Daily(DailyQueueFilter filter, CancellationToken ct)
    {
        return db.Tokens.Include(x => x.Provider)
            .Where(x => x.ServiceId == filter.ServiceId && x.BookingDate == filter.Date)
            .Where(x => filter.StaffId == null || x.ProviderId == null || db.StaffCounterAssignments.Any(a => a.CounterId == x.ProviderId && a.StaffUserId == filter.StaffId && a.IsActive && a.Counter.IsActive))
            .OrderBy(x => x.TokenNumber)
            .Skip((filter.Page - 1) * Limits.PageSize)
            .Take(Limits.PageSize)
            .ToListAsync(ct);
    }

    public Task<Token?> Next(NextTicketQuery filter, CancellationToken ct)
    {
        return Waiting(filter.ServiceId, filter.Date)
            .Where(x => x.ProviderId == null || x.ProviderId == filter.CounterId)
            .OrderBy(x => x.TokenNumber)
            .FirstOrDefaultAsync(ct);
    }

    public Task<List<long?>> Ahead(Token token, CancellationToken ct)
    {
        return EligibleWaiting(token.ServiceId, token.BookingDate)
            .Where(x => x.TokenNumber < token.TokenNumber)
            .OrderBy(x => x.TokenNumber)
            .Select(x => x.ProviderId)
            .ToListAsync(ct);
    }

    public Task<List<long?>> WaitingQueue(long service, DateOnly date, CancellationToken ct)
    {
        return EligibleWaiting(service, date)
            .OrderBy(x => x.TokenNumber)
            .Select(x => x.ProviderId)
            .ToListAsync(ct);
    }

    public Task<Dictionary<long, int>> WaitingCounts(DateOnly date, CancellationToken ct)
    {
        return db.Tokens
            .Where(x => x.BookingDate == date && x.Status == TokenStatus.Waiting)
            .GroupBy(x => x.ServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ServiceId, x => x.Count, ct);
    }

    private IQueryable<Token> EligibleWaiting(long service, DateOnly date)
    {
        return Waiting(service, date)
            .Where(x => x.ProviderId == null || db.Counters.Any(c => c.IsActive &&
                c.ServiceId == service && c.CounterId == x.ProviderId));
    }

    private IQueryable<Token> Waiting(long service, DateOnly date)
    {
        return db.Tokens
            .Where(x => x.ServiceId == service && x.BookingDate == date && x.Status == TokenStatus.Waiting);
    }
}
