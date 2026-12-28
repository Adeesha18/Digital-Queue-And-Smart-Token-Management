namespace DigitalQueue.Common.Models;

public record AccessPermissions
{
    public required ResourceAccess Services { get; init; }
    public required ResourceAccess Queue { get; init; }
    public required ResourceAccess Bookings { get; init; }
    public required ResourceAccess Counters { get; init; }
    public required ResourceAccess Staff { get; init; }
    public required ResourceAccess Reports { get; init; }
    public required bool AssignedOnly { get; init; }
}
