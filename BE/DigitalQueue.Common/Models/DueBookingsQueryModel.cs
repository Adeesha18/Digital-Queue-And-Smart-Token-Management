namespace DigitalQueue.Common.Models;

public record DueBookingsQuery
{
    public required DateOnly Date { get; init; }
    public long? ServiceId { get; init; }
    public long? UserId { get; init; }
    public long? StaffId { get; init; }
}
