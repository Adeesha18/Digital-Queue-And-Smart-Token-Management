using DigitalQueue.Data.Entities;

namespace DigitalQueue.Common.Models;

public record EffectiveSchedule
{
    public required bool IsOpen { get; init; }
    public required TimeOnly Opens { get; init; }
    public required TimeOnly Closes { get; init; }
    public List<ServiceBreak> Breaks { get; init; } = [];
}
