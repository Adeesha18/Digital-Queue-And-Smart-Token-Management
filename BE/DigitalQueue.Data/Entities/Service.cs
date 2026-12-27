using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class Service
{
    public string? Description { get; set; }
    public string? Prefix { get; set; }
    public bool Appointments { get; set; } = true;
    public bool InheritOrganizationHours { get; set; }
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] Version { get; set; } = [];
    public long ServiceId
    {
        get; set;
    }
    public string Name { get; set; } = null!;
    public ServiceProvider? Organization { get; set; }
    public long? ServiceProviderId { get; set; }
    public string? Code { get; set; }
    public int EstimatedDurationMinutes { get; set; }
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
