using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record HistoryEntry
{
    public TokenStatus? OldStatus { get; init; }
    public required TokenStatus NewStatus { get; init; }
    public required DateTime ChangedAtUtc { get; init; }
    public required string ActorType { get; init; }
    public long? CounterId { get; init; }
    public string? Reason { get; init; }
}
