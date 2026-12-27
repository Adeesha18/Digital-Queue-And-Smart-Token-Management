namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class TokensController(ITokenService service) : ControllerBase
{
    [HttpPost(ApiRoutes.Tokens)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Ticket> Book(BookingRequest request, CancellationToken ct) => service.Book(request, ct);

    [HttpGet(ApiRoutes.MyTokens)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Ticket[]> Mine(int? page, CancellationToken ct) => service.Mine(page, ct);

    [HttpGet(ApiRoutes.History)]

    public Task<HistoryEntry[]> History(long tokenId, CancellationToken ct) => service.History(tokenId, ct);

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Policies.CancelTokens)]
    public Task<Ticket> Cancel(long tokenId, ReasonRequest? request, CancellationToken ct) => service.Cancel(tokenId, request, ct);

}
