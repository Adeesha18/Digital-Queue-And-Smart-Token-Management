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

    public Task<List<QueueTicket>> Daily(DailyQueueFilter filter, CancellationToken ct)
    {
        var tickets = db.Tokens.Where(token =>
            token.ServiceId == filter.ServiceId && token.BookingDate == filter.Date);

        if (filter.StaffId is long staffId)
        {
            var assignedCounters = db.StaffCounterAssignments
                .Where(assignment => assignment.StaffUserId == staffId && assignment.IsActive
                    && assignment.Counter.IsActive && assignment.Counter.ServiceId == filter.ServiceId)
                .Select(assignment => assignment.CounterId);

            // Shared tickets are visible until a specific counter takes them.
            tickets = tickets.Where(token =>
                (token.ProviderId == null || assignedCounters.Contains(token.ProviderId.Value))
                && (token.CounterId == null || assignedCounters.Contains(token.CounterId.Value)));
        }

        return tickets
            .OrderBy(token => token.TokenNumber)
            .Skip((filter.Page - 1) * Limits.PageSize)
            .Take(Limits.PageSize)
            .Select(token => new QueueTicket
            {
                TokenId = token.TokenId,
                ServiceId = token.ServiceId,
                BookingDate = token.BookingDate,
                TokenNumber = token.TokenNumber,
                Status = token.Status,
                CounterId = token.CounterId,
                ProviderId = token.ProviderId,
                AppointmentTime = token.AppointmentTime,
                ProviderName = token.Provider == null ? null : token.Provider.Name,
                DisplayToken = token.DisplayToken ?? token.TokenNumber.ToString(),
                ServiceName = token.IssuedServiceName,
                CustomerName = token.User.Name,
                CustomerEmail = token.User.Email
            })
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
