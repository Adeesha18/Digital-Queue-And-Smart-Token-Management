namespace DigitalQueue.Services;

public sealed class QueueService(IQueueRepository queue, ITokenRepository tokens, ICounterRepository counters, IReportRepository reports, RequestScope scope) : IQueueService
{
    public async Task<Ticket[]> Daily(long serviceId, DateOnly date, int? page, CancellationToken ct)
    {
        Require(date != default, "Date required.", 400);
        await scope.CheckAccess(serviceId, null, ct);
        if (date == scope.Today)
            await scope.Activate(serviceId, ct);
        return (await queue.Daily(scope.Staff, serviceId, date, PageNumber(page), ct)).Select(t => Describe(t) with { PatientName = t.User.Name }).ToArray();
    }

    public async Task<Tracking> Position(long tokenId, CancellationToken ct)
    {
        var token = Found(await tokens.Find(tokenId, ct));
        await scope.CheckTokenAccess(token, ct);
        if (token.BookingDate == scope.Today)
            await scope.Activate(token.ServiceId, ct);
        if (token.Status != TokenStatus.Waiting)
            return new(Describe(token), null, null, null);
        var ahead = await queue.Ahead(token, ct);
        double? estimate = null;
        if (token.BookingDate == scope.Today)
        {
            var active = token.ProviderId != null ? 1 : await counters.ActiveCount(token.ServiceId, null, ct);
            var recent = await reports.Recent(token.ServiceId, ct);
            if (active > 0 && recent.Count >= 3)
                estimate = Math.Round(recent.Average() * ahead / active, 2);
        }
        return new(Describe(token), ahead + 1, ahead, estimate);
    }

    public async Task<Ticket> Call(long counterId, CancellationToken ct)
    {
        var counter = Found(await counters.Find(counterId, ct));
        await scope.CheckAccess(counter.ServiceId, counterId, ct);
        Require(counter.IsActive && counter.Service.IsActive, "Counter or service inactive.");
        Require(!counter.Tokens.Any(x => x.OccupiesCounter), "Counter busy.");
        await scope.Activate(counter.ServiceId, ct);
        var token = await queue.Next(counterId, counter.ServiceId, scope.Today, ct) ?? throw new RequestFailure(409, "No waiting tokens.");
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
        Require(token.Status == expected && token.CounterId != null, "Invalid token transition.");
        Require(next != TokenStatus.Skipped || !string.IsNullOrWhiteSpace(reason), "Skip reason required.", 400);
        Change(token, next, scope.Id, reason);
        await queue.Save(ct);
        return Describe(token);
    }
}
