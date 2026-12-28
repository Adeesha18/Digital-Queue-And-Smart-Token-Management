namespace DigitalQueue.Common.Models;

public record ServiceInfo
{
    public required long ServiceId { get; init; }
    public required string Name { get; init; }
    public required int DailyTokenLimit { get; init; }
    public required bool IsActive { get; init; }
    public required int[] OpenDays { get; init; }
    public long? ServiceProviderId { get; init; }
    public string? Code { get; init; }
    public required int EstimatedDurationMinutes { get; init; }
    public string? Prefix { get; init; }
    public required bool Appointments { get; init; }
    public string? Description { get; init; }
    public required Hours[] Schedule { get; init; }
    public required byte[] Version { get; init; }
    public required bool InheritOrganizationHours { get; init; }
}
