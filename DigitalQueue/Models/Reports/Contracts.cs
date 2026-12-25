namespace DigitalQueue.Models.Reports;

public record DailyReport(DateOnly Date, long? ServiceId, long? CounterId, bool ExcludesUnassigned, int TotalIssued, Dictionary<TokenStatus, int> Counts, double? AverageServiceMinutes, double? AverageWaitingMinutes);
