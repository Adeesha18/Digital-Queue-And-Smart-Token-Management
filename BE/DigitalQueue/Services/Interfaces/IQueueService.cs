namespace DigitalQueue.Services.Interfaces;

public interface IQueueService
{
    Task<Ticket[]> Daily(long serviceId, DateOnly date, int? page, CancellationToken ct);
    Task<Tracking> Position(long tokenId, CancellationToken ct);
    Task<Ticket> Call(long counterId, CancellationToken ct);
    Task<Ticket> Start(long tokenId, CancellationToken ct);
    Task<Ticket> Complete(long tokenId, CancellationToken ct);
    Task<Ticket> Skip(long tokenId, ReasonRequest request, CancellationToken ct);
}
