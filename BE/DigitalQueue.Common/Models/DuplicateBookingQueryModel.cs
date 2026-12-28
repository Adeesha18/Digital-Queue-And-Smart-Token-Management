namespace DigitalQueue.Common.Models;

public record DuplicateBookingQuery(long UserId, long ServiceId, DateOnly Date);
