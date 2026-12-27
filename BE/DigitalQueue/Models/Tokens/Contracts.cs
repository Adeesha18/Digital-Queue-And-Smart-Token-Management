namespace DigitalQueue.Models.Tokens;

public record BookingRequest([Range(1, long.MaxValue)] long ServiceId, DateOnly BookingDate, long? ProviderId = null, TimeOnly? AppointmentTime = null);
public record ReasonRequest([StringLength(Limits.ReasonLength)] string? Reason);
public record Ticket(long TokenId, long ServiceId, DateOnly BookingDate, int TokenNumber, TokenStatus Status, long? CounterId, long? ProviderId = null, TimeOnly? AppointmentTime = null, string? ProviderName = null, string? DisplayToken = null, string? ServiceName = null);
public record HistoryEntry(TokenStatus? OldStatus, TokenStatus NewStatus, DateTime ChangedAtUtc, string ActorType, long? CounterId, string? Reason);
