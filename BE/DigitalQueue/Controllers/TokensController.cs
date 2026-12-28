namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class TokensController(ITokenService tokenService) : ControllerBase
{
    [HttpPost(ApiRoutes.Tokens)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Ticket> Book(BookingRequest request, CancellationToken cancellationToken)
    {
        return tokenService.Book(request, cancellationToken);
    }

    [HttpGet(ApiRoutes.MyTokens)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Ticket[]> Mine(int? page, CancellationToken cancellationToken)
    {
        return tokenService.Mine(page, cancellationToken);
    }

    [HttpGet(ApiRoutes.History)]
    public Task<HistoryEntry[]> History(long tokenId, CancellationToken cancellationToken)
    {
        return tokenService.History(tokenId, cancellationToken);
    }

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Policies.CancelTokens)]
    public Task<Ticket> Cancel(
        long tokenId,
        ReasonRequest? request,
        CancellationToken cancellationToken)
    {
        return tokenService.Cancel(tokenId, request, cancellationToken);
    }
}
