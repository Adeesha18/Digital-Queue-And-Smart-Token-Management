using DigitalQueue.Common.Enums;
namespace DigitalQueue.Data.Entities;

public sealed class ServiceSchedule
{
    public TimeOnly Opens { get; set; } = new(9, 0);
    public TimeOnly Closes { get; set; } = new(17, 0);
    public List<ServiceBreak> Breaks { get; set; } = [];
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
