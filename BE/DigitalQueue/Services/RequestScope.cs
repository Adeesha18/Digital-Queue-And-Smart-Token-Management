namespace DigitalQueue.Services;

public sealed class RequestScope(IHttpContextAccessor accessor, TimeZoneInfo zone, ICounterRepository counters, IQueueRepository queue)
{
    public DateOnly Today { get; } = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    public IEnumerable<TimeOnly> Slots(DateOnly date)
    {
        TimeOnly[] slots = [new(9, 0), new(9, 30), new(10, 0), new(10, 30), new(11, 0),
            new(11, 30), new(12, 0), new(14, 0), new(14, 30), new(15, 0)];
        return slots.Where(time => date > Today || (date == Today && time > Now));
    }

    private TimeOnly Now => TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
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
    public void ValidateDate(DateOnly date) => Require(date >= Today && date <= Today.AddDays(15), "Choose today through 15 days ahead.", 400);
}
