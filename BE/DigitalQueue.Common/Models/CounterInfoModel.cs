using DigitalQueue.Data.Entities;

namespace DigitalQueue.Common.Models;

public record CounterInfo
{
    public required long CounterId { get; init; }
    public required string Name { get; init; }
    public required long ServiceId { get; init; }
    public required bool IsActive { get; init; }
    public long? CurrentTokenId { get; init; }
    public int? CurrentNumber { get; init; }
    public DateOnly? CurrentDate { get; init; }
    public required bool Offline { get; init; }
    public TimeOnly? Opens { get; init; }
    public TimeOnly? Closes { get; init; }
    public required List<ServiceBreak> Breaks { get; init; }
    public required byte[] Version { get; init; }
}
