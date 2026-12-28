namespace DigitalQueue.Common.Models;

public record CapacityResponse
{
    public required int Working { get; init; }
    public required int TotalMinutes { get; init; }
    public required int BreakMinutes { get; init; }
    public required int Capacity { get; init; }
    public int? Total { get; init; }
}
