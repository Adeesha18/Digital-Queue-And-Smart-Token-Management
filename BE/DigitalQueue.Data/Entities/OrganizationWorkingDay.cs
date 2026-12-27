namespace DigitalQueue.Data.Entities;

public sealed class OrganizationWorkingDay
{
    public long OrganizationWorkingDayId { get; set; }
    public long ServiceProviderId { get; set; }
    public byte DayOfWeek { get; set; } // Sunday 0 through Saturday 6
    public bool IsOpen { get; set; } = true;
    public TimeOnly Opens { get; set; } = new(Defaults.OpeningHour, 0);
    public TimeOnly Closes { get; set; } = new(Defaults.ClosingHour, 0);
    public ServiceProvider ServiceProvider { get; set; } = null!;
}
