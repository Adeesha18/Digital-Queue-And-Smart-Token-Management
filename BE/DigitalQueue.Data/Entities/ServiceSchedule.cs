using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class ServiceSchedule
{
    public long ScheduleId
    {
        get; set;
    }
    public long ServiceId
    {
        get; set;
    }
    public byte DayOfWeek
    {
        get; set;
    }
    public bool IsOpen
    {
        get; set;
    }
    public Service Service { get; set; } = null!;
}
