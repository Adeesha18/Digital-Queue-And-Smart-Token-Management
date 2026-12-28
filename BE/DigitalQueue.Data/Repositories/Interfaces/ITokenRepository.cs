namespace DigitalQueue.Data.Repositories.Interfaces;

public interface ITokenRepository
{
    Task<List<long>> NotificationOwners(DateOnly today, HashSet<long>? services, CancellationToken ct);
    Task<List<(long Provider, TimeOnly Time)>> Reserved(long service, DateOnly date, CancellationToken ct);
    Task<Token?> Find(long id, CancellationToken ct);
    Task<List<Token>> Mine(long user, int page, CancellationToken ct);
    Task<List<QueueHistory>> History(long id, CancellationToken ct);
    Task<bool> Duplicate(DuplicateBookingQuery filter, CancellationToken ct);
    Task<int> Allocate(long service, DateOnly date, CancellationToken ct);
    Task Save(Token token, CancellationToken ct);
}
