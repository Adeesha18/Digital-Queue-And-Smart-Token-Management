using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class User
{
    public long UserId
    {
        get; set;
    }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public long? ServiceProviderId { get; set; }
    public UserRole Role
    {
        get; set;
    }
    public bool IsActive
    {
        get; set;
    }
    public DateTime CreatedAtUtc
    {
        get; set;
    }
}
