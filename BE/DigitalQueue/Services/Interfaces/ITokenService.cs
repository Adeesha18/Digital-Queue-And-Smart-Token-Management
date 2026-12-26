namespace DigitalQueue.Services.Interfaces;

public interface ITokenService
{
    Task<Ticket> Book(BookingRequest request, CancellationToken ct);
    Task<Ticket[]> Mine(int? page, CancellationToken ct);
    Task<HistoryEntry[]> History(long tokenId, CancellationToken ct);
    Task<Ticket> Cancel(long tokenId, ReasonRequest? request, CancellationToken ct);
}
