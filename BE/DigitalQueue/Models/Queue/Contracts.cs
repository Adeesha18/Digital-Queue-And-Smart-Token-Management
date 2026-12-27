namespace DigitalQueue.Models.Queue;

public record Serving(string Counter, string DisplayToken, TokenStatus Status);
public record Tracking(Ticket Token, int? Position, int? CustomersAhead, double? ApproximateMinutes,
    string OrganizationName, string ServiceName, string? CounterName, Serving[] CurrentlyServing,
    DateTime LastUpdatedUtc, TimeOnly? EstimatedStart, TimeOnly? Opens, TimeOnly? Closes,
    ServiceBreak? NextBreak, string? Notice);
