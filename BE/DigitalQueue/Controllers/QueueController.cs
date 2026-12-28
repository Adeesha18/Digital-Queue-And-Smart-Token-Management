namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class QueueController(IQueueService queueService) : ControllerBase
{
    [HttpGet(ApiRoutes.Queue)]
    [Authorize(Policy = Policies.ReadQueue)]
    public Task<QueueTicket[]> Daily(
        long serviceId,
        [FromQuery] QueueQuery query,
        CancellationToken cancellationToken)
    {
        return queueService.Daily(serviceId, query, cancellationToken);
    }

    [HttpGet(ApiRoutes.Position)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Tracking> Position(long tokenId, CancellationToken cancellationToken)
    {
        return queueService.Position(tokenId, cancellationToken);
    }

    [HttpPost(ApiRoutes.CallNext)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Call(long counterId, CancellationToken cancellationToken)
    {
        return queueService.Call(counterId, cancellationToken);
    }

    [HttpPost(ApiRoutes.Start)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Start(long tokenId, CancellationToken cancellationToken)
    {
        return queueService.Start(tokenId, cancellationToken);
    }

    [HttpPost(ApiRoutes.Complete)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Complete(long tokenId, CancellationToken cancellationToken)
    {
        return queueService.Complete(tokenId, cancellationToken);
    }

    [HttpPost(ApiRoutes.Skip)]
    [Authorize(Policy = Policies.MoveTickets)]
    public Task<Ticket> Skip(long tokenId, ReasonRequest request, CancellationToken cancellationToken)
    {
        return queueService.Skip(tokenId, request, cancellationToken);
    }
}
