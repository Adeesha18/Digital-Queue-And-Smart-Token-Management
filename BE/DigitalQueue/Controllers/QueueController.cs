namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class QueueController(IQueueService service) : ControllerBase
{
    [HttpGet(ApiRoutes.Queue)]
    [Authorize(Policy = Policies.ReadQueue)]
    public Task<Ticket[]> Daily(long serviceId, DateOnly date, int? page, CancellationToken ct) => service.Daily(serviceId, date, page, ct);

    [HttpGet(ApiRoutes.Position)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Tracking> Position(long tokenId, CancellationToken ct) => service.Position(tokenId, ct);

    [HttpPost(ApiRoutes.CallNext)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Call(long counterId, CancellationToken ct) => service.Call(counterId, ct);

    [HttpPost(ApiRoutes.Start)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Start(long tokenId, CancellationToken ct) => service.Start(tokenId, ct);

    [HttpPost(ApiRoutes.Complete)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Complete(long tokenId, CancellationToken ct) => service.Complete(tokenId, ct);

    [HttpPost(ApiRoutes.Skip)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Skip(long tokenId, ReasonRequest request, CancellationToken ct) => service.Skip(tokenId, request, ct);

}
