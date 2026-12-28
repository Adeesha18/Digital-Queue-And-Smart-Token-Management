using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record LoginResponse
{
    public required string AccessToken { get; init; }
    public required UserRole Role { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
}
