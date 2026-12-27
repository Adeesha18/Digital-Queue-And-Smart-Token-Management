namespace DigitalQueue.Data.Entities;

public sealed class OrganizationHoliday
{
    public long OrganizationHolidayId { get; set; }
    public long ServiceProviderId { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly Date { get; set; }
    public ServiceProvider ServiceProvider { get; set; } = null!;
}