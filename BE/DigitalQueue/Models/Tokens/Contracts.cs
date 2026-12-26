namespace DigitalQueue.Models.Tokens;

public record BookingRequest([Range(1, long.MaxValue)] long ServiceId, DateOnly BookingDate);
public record ReasonRequest([StringLength(500)] string? Reason);
public record Ticket(long TokenId, long ServiceId, DateOnly BookingDate, int TokenNumber, TokenStatus Status, long? CounterId);
public record HistoryEntry(TokenStatus? OldStatus, TokenStatus NewStatus, DateTime ChangedAtUtc, string ActorType, long? CounterId, string? Reason);
