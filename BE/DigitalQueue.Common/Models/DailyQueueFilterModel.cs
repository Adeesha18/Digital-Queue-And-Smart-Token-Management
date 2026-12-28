namespace DigitalQueue.Common.Models;

public record DailyQueueFilter
{
    public required long ServiceId { get; init; }
    public required DateOnly Date { get; init; }
    public required int Page { get; init; }
    public long? StaffId { get; init; }
}
