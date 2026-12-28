namespace DigitalQueue.Common.Models;

public record DailyReportQuery(DateOnly Date, long? ServiceId, long? CounterId);
