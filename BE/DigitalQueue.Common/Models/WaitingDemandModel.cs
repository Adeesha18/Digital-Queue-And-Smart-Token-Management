namespace DigitalQueue.Common.Models;

public record WaitingDemand(IEnumerable<long?> Earlier, long? ProviderId);
