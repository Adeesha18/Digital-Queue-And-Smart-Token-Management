using DigitalQueue.Data.Entities;

namespace DigitalQueue.Common.Models;

public record Tracking
{
    public required Ticket Token { get; init; }
    public int? Position { get; init; }
    public int? CustomersAhead { get; init; }
    public double? ApproximateMinutes { get; init; }
    public required string OrganizationName { get; init; }
    public required string ServiceName { get; init; }
    public string? CounterName { get; init; }
    public required Serving[] CurrentlyServing { get; init; }
    public required DateTime LastUpdatedUtc { get; init; }
    public TimeOnly? EstimatedStart { get; init; }
    public TimeOnly? Opens { get; init; }
    public TimeOnly? Closes { get; init; }
    public ServiceBreak? NextBreak { get; init; }
    public string? Notice { get; init; }
}
