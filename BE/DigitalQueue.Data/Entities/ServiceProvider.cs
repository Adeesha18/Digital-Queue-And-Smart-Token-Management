namespace DigitalQueue.Data.Entities;

public sealed class ServiceProvider
{
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TimeZoneId { get; set; }
    public int AdvanceDays { get; set; } = 15;
    public int Padding { get; set; } = 3;
    public string Prefix { get; set; } = "";
    public bool Appointments { get; set; } = true;
    public TimeOnly Opens { get; set; } = new(9, 0);
    public TimeOnly Closes { get; set; } = new(18, 0);
    public List<OrganizationWorkingDay> WorkingDays { get; set; } = [];
    public List<OrganizationHoliday> Holidays { get; set; } = [];
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] Version { get; set; } = [];
    public long ServiceProviderId { get; set; }
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string Description { get; set; } = null!;
    public bool IsActive { get; set; }
}
