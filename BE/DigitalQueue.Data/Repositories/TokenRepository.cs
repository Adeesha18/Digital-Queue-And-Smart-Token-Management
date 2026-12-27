namespace DigitalQueue.Data.Repositories;

public sealed class TokenRepository(DigitalQueueDbContext db) : ITokenRepository
{
    public async Task<List<(long Provider, TimeOnly Time)>> Reserved(long service, DateOnly date, CancellationToken ct)
    {
        var slots = await db.Tokens.Where(t => t.ServiceId == service && t.BookingDate == date &&
            t.IsActiveBooking && t.ProviderId != null && t.AppointmentTime != null)
            .Select(t => new { t.ProviderId, t.AppointmentTime }).ToListAsync(ct);
        return slots.Select(t => (t.ProviderId!.Value, t.AppointmentTime!.Value)).ToList();
    }

    public Task<Token?> Find(long id, CancellationToken ct)
    {
        return db.Tokens.Include(x => x.Provider)
            .SingleOrDefaultAsync(x => x.TokenId == id, ct);
    }

    public Task<List<Token>> Mine(long user, int page, CancellationToken ct)
    {
        return db.Tokens.Include(x => x.Provider)
            .Where(x => x.UserId == user)
            .OrderByDescending(x => x.TokenId)
            .Skip((page - 1) * Limits.PageSize)
            .Take(Limits.PageSize)
            .ToListAsync(ct);
    }

    public Task<List<QueueHistory>> History(long id, CancellationToken ct)
    {
        return db.QueueHistory
            .Where(x => x.TokenId == id)
            .OrderBy(x => x.ChangedAtUtc).ThenBy(x => x.HistoryId)
            .ToListAsync(ct);
    }

    public Task<bool> Duplicate(long user, long service, DateOnly date, CancellationToken ct)
    {
        return db.Tokens.AnyAsync(x => x.UserId == user && x.ServiceId == service && x.BookingDate == date && x.IsActiveBooking, ct);
    }

    public async Task<int> Allocate(long service, DateOnly date, CancellationToken ct)
    {
        var sequence = await db.TokenSequence.FindAsync([service, date], ct);
        if (sequence == null)
        {
            sequence = new TokenSequence { ServiceId = service, BookingDate = date };
            db.TokenSequence.Add(sequence);
        }
        return checked(++sequence.LastTokenNumber);
    }

    public Task Save(Token token, CancellationToken ct)
    {
        if (token.TokenId == 0)
            db.Tokens.Add(token);
        return db.SaveChangesAsync(ct);
    }


}
