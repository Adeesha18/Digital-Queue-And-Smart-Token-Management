using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class Service
{
    public long ServiceId
    {
        get; set;
    }
    public string Name { get; set; } = null!;
    public long? ServiceProviderId { get; set; }
    public string? Code { get; set; }
    public int? EstimatedDurationMinutes { get; set; }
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
