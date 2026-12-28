namespace DigitalQueue.Common.Models;

public record ProviderSlots(
    long CounterId,
    string Name,
    IEnumerable<TimeOnly> Slots);
