using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class StaffCounterAssignment
{
    public long StaffUserId
    {
        get; set;
    }
    public long CounterId
    {
        get; set;
    }
    public bool IsActive
    {
        get; set;
    }
    public DateTime AssignedAtUtc
    {
        get; set;
    }
    public User Staff { get; set; } = null!;
    public Counter Counter { get; set; } = null!;
}
