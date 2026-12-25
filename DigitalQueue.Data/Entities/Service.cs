using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class Service
{
    public long ServiceId
    {
        get; set;
    }
    public string Name { get; set; } = null!;
    public int DailyTokenLimit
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
    public List<ServiceSchedule> Schedule { get; set; } = [];
}
