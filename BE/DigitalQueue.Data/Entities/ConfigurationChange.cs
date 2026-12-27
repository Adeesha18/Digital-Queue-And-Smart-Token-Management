namespace DigitalQueue.Data.Entities;

public sealed class ConfigurationChange
{
    public long Id { get; set; }
    public long ActorId { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public required string Resource { get; set; }
    public required string Before { get; set; }
    public required string After { get; set; }
}
