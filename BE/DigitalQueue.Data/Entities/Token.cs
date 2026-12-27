using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class Token
{
    public string? DisplayToken { get; set; }
    public string? IssuedServiceName { get; set; }
    public string? IssuedOrganizationName { get; set; }
    public Counter? Provider { get; set; }
    public long? ProviderId { get; set; }
    public TimeOnly? AppointmentTime { get; set; }
    public long TokenId
    {
        get; set;
    }
    public long UserId
    {
        get; set;
    }
    public long ServiceId
    {
        get; set;
    }
    public long? CounterId
    {
        get; set;
    }
    public DateOnly BookingDate
    {
        get; set;
    }
    public int TokenNumber
    {
        get; set;
    }
    public TokenStatus Status
    {
        get; set;
    }
    public bool IsActiveBooking
    {
        get; set;
    }
    public bool OccupiesCounter
    {
        get; set;
    }
    public DateTime IssuedAtUtc
    {
        get; set;
    }
    public DateTime? CalledAtUtc
    {
        get; set;
    }
    public DateTime? StartedAtUtc
    {
        get; set;
    }
    public DateTime? CompletedAtUtc
    {
        get; set;
    }
    public User User { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public Counter? Counter
    {
        get; set;
    }
    public List<QueueHistory> History { get; set; } = [];
}
