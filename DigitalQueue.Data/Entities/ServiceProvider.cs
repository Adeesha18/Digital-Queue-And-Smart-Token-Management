namespace DigitalQueue.Data.Entities;

public sealed class ServiceProvider
{
    public long ServiceProviderId { get; set; }
    public string Name { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string Description { get; set; } = null!;
    public bool IsActive { get; set; }
}
