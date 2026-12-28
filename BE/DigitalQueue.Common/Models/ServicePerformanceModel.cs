namespace DigitalQueue.Common.Models;

public record ServicePerformance
{
    public required long ServiceId { get; init; }
    public required string Name { get; init; }
    public required bool IsActive { get; init; }
    public required int ConfiguredMinutes { get; init; }
    public double? ActualAverageMinutes { get; init; }
    public required int SampleCount { get; init; }
    public required int ActiveCounters { get; init; }
    public required int WaitingCount { get; init; }
}
