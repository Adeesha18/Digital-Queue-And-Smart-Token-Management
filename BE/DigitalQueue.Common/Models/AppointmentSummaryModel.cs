namespace DigitalQueue.Common.Models;

public record AppointmentSummary
{
    public required long ServiceId { get; init; }
    public long? ProviderId { get; init; }
    public required DateOnly BookingDate { get; init; }
    public TimeOnly? AppointmentTime { get; init; }
}
