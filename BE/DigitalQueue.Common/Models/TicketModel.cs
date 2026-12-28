using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record Ticket
{
    public required long TokenId { get; init; }
    public required long ServiceId { get; init; }
    public required DateOnly BookingDate { get; init; }
    public required int TokenNumber { get; init; }
    public required TokenStatus Status { get; init; }
    public long? CounterId { get; init; }
    public long? ProviderId { get; init; }
    public TimeOnly? AppointmentTime { get; init; }
    public string? ProviderName { get; init; }
    public string? DisplayToken { get; init; }
    public string? ServiceName { get; init; }
}
