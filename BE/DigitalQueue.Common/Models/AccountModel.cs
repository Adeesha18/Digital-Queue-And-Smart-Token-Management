using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record Account
{
    public required long UserId { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required UserRole Role { get; init; }
    public required bool IsActive { get; init; }
    public required long[] CounterIds { get; init; }
}
