namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class TokensController(ITokenService service) : ControllerBase
{
    [HttpPost("api/tokens")]
    [Authorize(Roles = "Customer")]
    public Task<Ticket> Book(BookingRequest request, CancellationToken ct) => service.Book(request, ct);

    [HttpGet("api/tokens/me")]
    [Authorize(Roles = "Customer")]
    public Task<Ticket[]> Mine(int? page, CancellationToken ct) => service.Mine(page, ct);

    [HttpGet("api/tokens/{tokenId}/history")]

    public Task<HistoryEntry[]> History(long tokenId, CancellationToken ct) => service.History(tokenId, ct);

    [HttpPost("api/tokens/{tokenId}/cancel")]
    [Authorize(Roles = "Customer,Staff")]
    public Task<Ticket> Cancel(long tokenId, ReasonRequest? request, CancellationToken ct) => service.Cancel(tokenId, request, ct);

}
