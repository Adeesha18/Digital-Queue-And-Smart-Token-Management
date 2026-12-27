using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class Counter
{
    public bool Offline { get; set; }
    public TimeOnly? Opens { get; set; }
    public TimeOnly? Closes { get; set; }
    public List<ServiceBreak> Breaks { get; set; } = [];
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] Version { get; set; } = [];
    public long CounterId
    {
        get; set;
    }
    public long ServiceId
    {
        get; set;
    }
    public string Name { get; set; } = null!;
    public bool IsActive
    {
        get; set;
    }
    public Service Service { get; set; } = null!;
    public List<StaffCounterAssignment> Assignments { get; set; } = [];
    public List<Token> Tokens { get; set; } = [];
}
