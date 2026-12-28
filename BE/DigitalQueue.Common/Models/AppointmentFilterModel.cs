namespace DigitalQueue.Common.Models;

public record AppointmentFilter(long ServiceId, DateOnly FromDate, long? CounterId);
