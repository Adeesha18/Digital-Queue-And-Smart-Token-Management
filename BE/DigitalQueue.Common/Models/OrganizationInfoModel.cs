namespace DigitalQueue.Common.Models;

public record OrganizationInfo
{
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
}
