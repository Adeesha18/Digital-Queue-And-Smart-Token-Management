namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class QueueController(IQueueService service) : ControllerBase
{
    [HttpGet("api/services/{serviceId}/queue")]
    [Authorize(Policy = PermissionService.ReadQueue)]
    public Task<Ticket[]> Daily(long serviceId, DateOnly date, int? page, CancellationToken ct) => service.Daily(serviceId, date, page, ct);

    [HttpGet("api/tokens/{tokenId}/position")]
    [Authorize(Policy = PermissionService.BookTokens)]
    public Task<Tracking> Position(long tokenId, CancellationToken ct) => service.Position(tokenId, ct);

    [HttpPost("api/counters/{counterId}/call-next")]
    [Authorize(Policy = PermissionService.MoveTickets)]
    public Task<Ticket> Call(long counterId, CancellationToken ct) => service.Call(counterId, ct);

    [HttpPost("api/tokens/{tokenId}/start")]
    [Authorize(Policy = PermissionService.MoveTickets)]
    public Task<Ticket> Start(long tokenId, CancellationToken ct) => service.Start(tokenId, ct);

    [HttpPost("api/tokens/{tokenId}/complete")]
    [Authorize(Policy = PermissionService.MoveTickets)]
    public Task<Ticket> Complete(long tokenId, CancellationToken ct) => service.Complete(tokenId, ct);

    [HttpPost("api/tokens/{tokenId}/skip")]
    [Authorize(Policy = PermissionService.MoveTickets)]
    public Task<Ticket> Skip(long tokenId, ReasonRequest request, CancellationToken ct) => service.Skip(tokenId, request, ct);

}
