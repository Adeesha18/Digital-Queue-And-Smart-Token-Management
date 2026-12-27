namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IQueueRepository
{
    Task<List<Token>> Due(DateOnly date, long? service, long? user, long? staff, CancellationToken ct);
    Task Save(CancellationToken ct);
    Task<List<Token>> Daily(long? staff, long service, DateOnly date, int page, CancellationToken ct);
    Task<Token?> Next(long counter, long service, DateOnly date, CancellationToken ct);
    Task<List<long?>> Ahead(Token token, CancellationToken ct);
    Task<List<long?>> WaitingQueue(long service, DateOnly date, CancellationToken ct);
    Task<Dictionary<long, int>> WaitingCounts(DateOnly date, CancellationToken ct);
}
