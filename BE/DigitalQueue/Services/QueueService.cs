namespace DigitalQueue.Services;

public sealed class QueueService(IQueueRepository queue, ITokenRepository tokens, ICounterRepository counters, TicketTracker tracker, RequestScope scope, IServiceRepository services, ServiceCalendar calendar) : IQueueService
{
    public async Task<Ticket[]> Daily(long serviceId, DateOnly date, int? page, CancellationToken ct)
    {
        Require(date != default, Messages.DateRequired, StatusCodes.Status400BadRequest);
        await scope.CheckAccess(serviceId, null, ct);
        if (date == scope.Today)
            await scope.Activate(serviceId, ct);
        return (await queue.Daily(scope.Staff, serviceId, date, PageNumber(page), ct)).Select(Describe).ToArray();
    }

    public async Task<Tracking> Position(long tokenId, CancellationToken ct)
    {
        var token = Found(await tokens.Find(tokenId, ct));
        await scope.CheckTokenAccess(token, ct);
        if (token.BookingDate == scope.Today)
            await scope.Activate(token.ServiceId, ct);
        return await tracker.Snapshot(token, ct);
    }

    public async Task<Ticket> Call(long counterId, CancellationToken ct)
    {
        var counter = Found(await counters.Find(counterId, ct));
        await scope.CheckAccess(counter.ServiceId, counterId, ct);
        Require(counter.IsActive && counter.Service.IsActive, Messages.CounterInactive);
        var service = Found(await services.Find(counter.ServiceId, ct));
        Require(calendar.OpenNow(service, counter), Messages.CounterClosed);
        Require(!counter.Tokens.Any(x => x.OccupiesCounter), Messages.CounterBusy);
        await scope.Activate(counter.ServiceId, ct);
        var token = await queue.Next(counterId, counter.ServiceId, scope.Today, ct) ?? throw new RequestFailure(StatusCodes.Status409Conflict, Messages.NoWaiting);
        token.CounterId = counterId;
        Change(token, TokenStatus.Called, scope.Id);
        await queue.Save(ct);
        return Describe(token);
    }

    public Task<Ticket> Start(long tokenId, CancellationToken ct)
    {
        return Process(tokenId, TokenStatus.InService, null, ct);
    }

    public Task<Ticket> Complete(long tokenId, CancellationToken ct)
    {
        return Process(tokenId, TokenStatus.Completed, null, ct);
    }

    public Task<Ticket> Skip(long tokenId, ReasonRequest request, CancellationToken ct)
    {
        return Process(tokenId, TokenStatus.Skipped, request.Reason, ct);
    }

    private async Task<Ticket> Process(long id, TokenStatus next, string? reason, CancellationToken ct)
    {
        var token = Found(await tokens.Find(id, ct));
        await scope.CheckAccess(token.ServiceId, token.CounterId, ct);
        var expected = next == TokenStatus.Completed ? TokenStatus.InService : TokenStatus.Called;
        Require(token.Status == expected && token.CounterId != null, Messages.InvalidTransition);
        Require(next != TokenStatus.Skipped || !string.IsNullOrWhiteSpace(reason), Messages.SkipReasonRequired, StatusCodes.Status400BadRequest);
        Change(token, next, scope.Id, reason);
        await queue.Save(ct);
        return Describe(token);
    }
}
