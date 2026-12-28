namespace DigitalQueue.Services;

public sealed class TokenService(
    ITokenRepository tokens,
    ICounterRepository counters,
    IServiceManagementService services,
    RequestScope scope,
    IServiceRepository catalog,
    ServiceCalendar calendar) : ITokenService
{
    public async Task<Ticket> Book(BookingRequest request, CancellationToken ct)
    {
        var date = request.BookingDate;
        var service = request.ServiceId;
        var availability = await services.Availability(service, date, ct);
        Require(availability.IsOpen, availability.Reason ?? Messages.ServiceClosed);
        Require(availability.Remaining > 0, availability.Reason ?? Messages.NoCapacity);
        Require(!await tokens.Duplicate(new DuplicateBookingQuery(scope.Id, service, date), ct), Messages.DuplicateBooking);
        Require(request.ProviderId.HasValue == request.AppointmentTime.HasValue, Messages.AppointmentPair, StatusCodes.Status400BadRequest);
        var item = Found(await catalog.Find(service, ct));
        if (request.ProviderId is long provider)
        {
            var desk = Found(await counters.Find(provider, ct));
            Require(desk.IsActive && desk.ServiceId == service, Messages.ProviderUnavailable);
            var time = request.AppointmentTime!.Value;
            Require(calendar.Slots(item, date, desk).Contains(time), Messages.FutureSlotRequired, StatusCodes.Status400BadRequest);
        }
        if (date == scope.Today)
            await scope.Activate(service, ct);
        var token = new Token { ProviderId = request.ProviderId, AppointmentTime = request.AppointmentTime, UserId = scope.Id, ServiceId = service, BookingDate = date, TokenNumber = await tokens.Allocate(service, date, ct), IssuedAtUtc = DateTime.UtcNow };
        var org = scope.Organization;
        token.IssuedOrganizationName = org.Name;
        token.IssuedServiceName = item.Name;
        token.DisplayToken = (org.Prefix.Length > 0 ? org.Prefix + Patterns.PrefixSeparator : "") + (item.Prefix ?? string.Format(Patterns.FallbackPrefix, service)) + token.TokenNumber.ToString(Patterns.DecimalFormat + org.Padding);
        Change(token, new TokenTransition(date == scope.Today ? TokenStatus.Waiting : TokenStatus.Booked, scope.Id));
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
        var history = await tokens.History(tokenId, ct);
        return history.Select(x => new HistoryEntry
        {
            OldStatus = x.OldStatus,
            NewStatus = x.NewStatus,
            ChangedAtUtc = DateTime.SpecifyKind(x.ChangedAtUtc, DateTimeKind.Utc),
            ActorType = x.ActorType,
            CounterId = x.CounterId,
            Reason = x.Reason
        }).ToArray();
    }

    public async Task<Ticket> Cancel(long tokenId, ReasonRequest? request, CancellationToken ct)
    {
        var token = await Accessible(tokenId, ct);
        Require(token.UserId == scope.Id || !string.IsNullOrWhiteSpace(request?.Reason), Messages.CancellationReasonRequired, StatusCodes.Status400BadRequest);
        Require(token.Status is TokenStatus.Booked or TokenStatus.Waiting, Messages.CannotCancel);
        Change(token, new TokenTransition(TokenStatus.Cancelled, scope.Id, request?.Reason));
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
