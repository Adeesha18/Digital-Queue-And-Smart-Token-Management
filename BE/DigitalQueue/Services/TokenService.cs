namespace DigitalQueue.Services;

public sealed class TokenService(ITokenRepository tokens, ICounterRepository counters, IServiceManagementService services, RequestScope scope, IServiceRepository catalog, ServiceCalendar calendar) : ITokenService
{
    public async Task<Ticket> Book(BookingRequest request, CancellationToken ct)
    {
        var date = request.BookingDate;
        var service = request.ServiceId;
        var availability = await services.Availability(service, date, ct);
        Require(availability.IsOpen, availability.Reason ?? "Service closed.");
        Require(availability.Remaining > 0, availability.Reason ?? "No remaining capacity.");
        Require(!await tokens.Duplicate(scope.Id, service, date, ct), "Already booked.");
        Require(request.ProviderId.HasValue == request.AppointmentTime.HasValue, "Select both provider and time.", 400);
        var item = Found(await catalog.Find(service, ct));
        if (request.ProviderId is long provider)
        {
            var desk = Found(await counters.Find(provider, ct));
            Require(desk.IsActive && desk.ServiceId == service, "Provider unavailable.");
            var time = request.AppointmentTime!.Value;
            Require(calendar.Slots(item, date, desk).Contains(time), "Choose a future appointment time.", 400);
        }
        if (date == scope.Today)
            await scope.Activate(service, ct);
        var token = new Token { ProviderId = request.ProviderId, AppointmentTime = request.AppointmentTime, UserId = scope.Id, ServiceId = service, BookingDate = date, TokenNumber = await tokens.Allocate(service, date, ct), IssuedAtUtc = DateTime.UtcNow };
        var org = scope.Organization;
        token.IssuedOrganizationName = org.Name;
        token.IssuedServiceName = item.Name;
        token.DisplayToken = (org.Prefix.Length > 0 ? org.Prefix + "-" : "") + (item.Prefix ?? $"S{service}-") + token.TokenNumber.ToString("D" + org.Padding);
        Change(token, date == scope.Today ? TokenStatus.Waiting : TokenStatus.Booked, scope.Id);
        await tokens.Save(token, ct);
        return Describe(token);
    }

    public async Task<Ticket[]> Mine(int? page, CancellationToken ct)
    {
        await scope.Activate(null, ct);
        return (await tokens.Mine(scope.Id, PageNumber(page), ct)).Select(Describe).ToArray();
    }

    public async Task<HistoryEntry[]> History(long tokenId, CancellationToken ct)
    {
        await Accessible(tokenId, ct);
        return (await tokens.History(tokenId, ct)).Select(x => new HistoryEntry(x.OldStatus, x.NewStatus, DateTime.SpecifyKind(x.ChangedAtUtc, DateTimeKind.Utc), x.ActorType, x.CounterId, x.Reason)).ToArray();
    }

    public async Task<Ticket> Cancel(long tokenId, ReasonRequest? request, CancellationToken ct)
    {
        var token = await Accessible(tokenId, ct);
        Require(token.UserId == scope.Id || !string.IsNullOrWhiteSpace(request?.Reason), "A cancellation reason is required.", 400);
        Require(token.Status is TokenStatus.Booked or TokenStatus.Waiting, "Token cannot be cancelled.");
        Change(token, TokenStatus.Cancelled, scope.Id, request?.Reason);
        await tokens.Save(token, ct);
        return Describe(token);
    }

    private async Task<Token> Accessible(long id, CancellationToken ct)
    {
        var t = Found(await tokens.Find(id, ct));
        await scope.CheckTokenAccess(t, ct);
        if (t.BookingDate == scope.Today)
            await scope.Activate(t.ServiceId, ct);
        return t;
    }
}
