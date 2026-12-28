namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IQueueRepository
{
    Task<List<Token>> Due(DueBookingsQuery filter, CancellationToken ct);
    Task Save(CancellationToken ct);
    Task<List<QueueTicket>> Daily(DailyQueueFilter filter, CancellationToken ct);
    Task<Token?> Next(NextTicketQuery filter, CancellationToken ct);
    Task<List<long?>> Ahead(Token token, CancellationToken ct);
    Task<List<long?>> WaitingQueue(long service, DateOnly date, CancellationToken ct);
    Task<Dictionary<long, int>> WaitingCounts(DateOnly date, CancellationToken ct);
}
