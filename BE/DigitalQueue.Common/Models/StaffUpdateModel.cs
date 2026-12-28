namespace DigitalQueue.Common.Models;

public record StaffUpdate(long StaffId, bool? IsActive = null, long[]? CounterIds = null);
