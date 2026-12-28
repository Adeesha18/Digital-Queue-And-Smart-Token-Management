namespace DigitalQueue.Common.Models;

// Only the authorized daily queue includes customer contact information.
public sealed record QueueTicket : Ticket
{
    public required string CustomerName { get; init; }
    public required string CustomerEmail { get; init; }
}
