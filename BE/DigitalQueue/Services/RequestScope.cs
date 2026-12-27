namespace DigitalQueue.Services;

public sealed class RequestScope(IHttpContextAccessor accessor, TimeZoneInfo zone, ICounterRepository counters, IQueueRepository queue)
{
    public DigitalQueue.Data.Entities.ServiceProvider Organization { get; private set; } = null!;
    public DateTime LocalNow { get; private set; }
    public DateOnly Today => DateOnly.FromDateTime(LocalNow);
    public TimeOnly Now => TimeOnly.FromDateTime(LocalNow);
    public DateOnly LastDate => Today.AddDays(Organization.AdvanceDays);

    public void Initialize(DigitalQueue.Data.Entities.ServiceProvider organization)
    {
        Organization = organization;
        LocalNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            organization.TimeZoneId is null ? zone : TimeZoneInfo.FindSystemTimeZoneById(organization.TimeZoneId));
    }

    public long Id => long.Parse(accessor.HttpContext!.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
    public bool Admin => accessor.HttpContext!.User.IsInRole(nameof(UserRole.Admin));
    public long? Staff => accessor.HttpContext!.User.IsInRole(nameof(UserRole.Staff)) ? Id : null;
    public bool Customer => accessor.HttpContext!.User.IsInRole(nameof(UserRole.Customer));
    public async Task CheckAccess(long service, long? counter, CancellationToken ct)
    {
        Allowed(Admin || Staff is long staff && await counters.Assigned(staff, service, counter, ct));
    }

    public async Task CheckTokenAccess(Token token, CancellationToken ct)
    {
        if (Customer)
            Allowed(token.UserId == Id);
        else
            await CheckAccess(token.ServiceId, token.ProviderId, ct);
    }
    public async Task Activate(long? service, CancellationToken ct)
    {
        var due = await queue.Due(Today, service, service == null && Customer ? Id : null, service == null ? Staff : null, ct);
        foreach (var t in due)
            Change(t, TokenStatus.Waiting, null);
        if (due.Count > 0)
            await queue.Save(ct);
    }
    public void ValidateDate(DateOnly date) => Require(date >= Today && date <= LastDate, Messages.OutsideBookingWindow, StatusCodes.Status400BadRequest);
}
