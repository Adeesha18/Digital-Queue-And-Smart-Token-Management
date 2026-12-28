namespace DigitalQueue.Services;

public sealed class RequestFailure(int status, string message) : Exception(message)
{
    public int Status => status;
}
public static class Rules
{
    public static void Require(bool valid, string message, int status = StatusCodes.Status409Conflict)
    {
        if (!valid)
            throw new RequestFailure(status, message);
    }

    public static T Found<T>(T? item) where T : class
    {
        return item ?? throw new RequestFailure(StatusCodes.Status404NotFound, Messages.NotFound);
    }

    public static void Allowed(bool permitted)
    {
        Require(permitted, Messages.Forbidden, StatusCodes.Status403Forbidden);
    }

    public static int PageNumber(int? page)
    {
        Require(page is null or >= 1 and <= Limits.MaxPage, Messages.InvalidPage, StatusCodes.Status400BadRequest);
        return page ?? 1;
    }

    public static Ticket Describe(Token t)
    {
        return new Ticket
        {
            TokenId = t.TokenId,
            ServiceId = t.ServiceId,
            BookingDate = t.BookingDate,
            TokenNumber = t.TokenNumber,
            Status = t.Status,
            CounterId = t.CounterId,
            ProviderId = t.ProviderId,
            AppointmentTime = t.AppointmentTime,
            ProviderName = t.Provider?.Name,
            DisplayToken = t.DisplayToken ?? t.TokenNumber.ToString(),
            ServiceName = t.IssuedServiceName
        };
    }

    public static void Change(Token t, TokenTransition transition)
    {
        var (status, actor, reason) = transition;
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
            ActorType = actor == null ? AuditLabels.SystemActor : AuditLabels.UserActor,
            CounterId = t.CounterId,
            Reason = reason?.Trim()
        });
        t.Status = status;
        t.OccupiesCounter = status is TokenStatus.Called or TokenStatus.InService;
        t.IsActiveBooking = t.OccupiesCounter || status is TokenStatus.Waiting or TokenStatus.Booked;
    }
}
