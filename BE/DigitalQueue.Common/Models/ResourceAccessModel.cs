namespace DigitalQueue.Common.Models;

public record ResourceAccess
{
    public required bool CanRead { get; init; }
    public required bool CanWrite { get; init; }
    public required bool CanUpdate { get; init; }
    public bool CanDelete { get; init; }
}
