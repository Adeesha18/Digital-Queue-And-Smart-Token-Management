using DigitalQueue.Data.Entities;

namespace DigitalQueue.Common.Models;

public record ProviderAvailability
{
    public required DateOnly Today { get; init; }
    public required int Remaining { get; init; }
    public required bool IsOpen { get; init; }
    public string? HolidayName { get; init; }
    public string? Reason { get; init; }
    public TimeOnly? Opens { get; init; }
    public TimeOnly? Closes { get; init; }
    public required int AverageMinutes { get; init; }
    public required int WaitingCount { get; init; }
    public required int AvailableCounters { get; init; }
    public int? EstimatedWaitMinutes { get; init; }
    public ServiceBreak? NextBreak { get; init; }
    public required IEnumerable<ProviderSlots> Providers { get; init; }
}
