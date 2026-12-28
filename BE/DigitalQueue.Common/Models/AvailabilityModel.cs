namespace DigitalQueue.Common.Models;

public record Availability
{
    public required DateOnly Date { get; init; }
    public required int Remaining { get; init; }
    public required bool IsOpen { get; init; }
    public string? HolidayName { get; init; }
    public string? Reason { get; init; }
}
