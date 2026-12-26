namespace DigitalQueue.Services;

public sealed class RequestFailure(int status, string message) : Exception(message)
{
    public int Status => status;
}
public static class Rules
{
    public static void Require(bool valid, string message, int status = 409)
    {
        if (!valid)
            throw new RequestFailure(status, message);
    }
    public static T Found<T>(T? item) where T : class => item ?? throw new RequestFailure(404, "Resource not found.");
    public static void Allowed(bool permitted) => Require(permitted, "Access denied.", 403);
    public static int PageNumber(int? page)
    {
        Require(page is null or >= 1 and <= 40000000, "Invalid page.", 400);
        return page ?? 1;
    }
    public static Ticket Describe(Token t) => new(t.TokenId, t.ServiceId, t.BookingDate, t.TokenNumber, t.Status, t.CounterId);
    public static void Change(Token t, TokenStatus status, long? actor, string? reason = null)
    {
        var now = DateTime.UtcNow;
        if (status == TokenStatus.Called)
            t.CalledAtUtc = now;
        if (status == TokenStatus.InService)
            t.StartedAtUtc = now;
        if (status == TokenStatus.Completed)
            t.CompletedAtUtc = now;
        t.History.Add(new QueueHistory
        {
            OldStatus = t.TokenId == 0 ? null : t.Status,
            NewStatus = status,
            ChangedAtUtc = now,
            ChangedByUserId = actor,
            ActorType = actor == null ? "System" : "User",
            CounterId = t.CounterId,
            Reason = reason?.Trim()
        });
        t.Status = status;
        t.OccupiesCounter = status is TokenStatus.Called or TokenStatus.InService;
        t.IsActiveBooking = t.OccupiesCounter || status is TokenStatus.Waiting or TokenStatus.Booked;
    }
}
public sealed class RequestScope(IHttpContextAccessor accessor, TimeZoneInfo zone, ICounterRepository counters, IQueueRepository queue)
{
    public DateOnly Today { get; } = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    public long Id => long.Parse(accessor.HttpContext!.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
    public long? Staff => accessor.HttpContext!.User.IsInRole("Staff") ? Id : null;
    public bool Customer => accessor.HttpContext!.User.IsInRole("Customer");
    public async Task CheckAccess(long service, long? counter, CancellationToken ct)
    {
        if (Staff is long staff)
            Allowed(await counters.Assigned(staff, service, counter, ct));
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
