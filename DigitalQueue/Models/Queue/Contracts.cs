namespace DigitalQueue.Models.Queue;

public record Tracking(Ticket Token, int? Position, int? CustomersAhead, double? ApproximateMinutes);
