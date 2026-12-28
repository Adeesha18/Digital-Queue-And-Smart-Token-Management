using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record DailyReport
{
    public required DateOnly Date { get; init; }
    public long? ServiceId { get; init; }
    public long? CounterId { get; init; }
    public required bool ExcludesUnassigned { get; init; }
    public required int TotalIssued { get; init; }
    public required Dictionary<TokenStatus, int> Counts { get; init; }
    public double? AverageServiceMinutes { get; init; }
    public double? AverageWaitingMinutes { get; init; }
}
