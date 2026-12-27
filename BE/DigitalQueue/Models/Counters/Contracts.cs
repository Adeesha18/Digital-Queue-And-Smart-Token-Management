namespace DigitalQueue.Models.Counters;

public record CounterRequest([Required, StringLength(100)] string Name, [Range(1, long.MaxValue)] long ServiceId);
public record CounterInfo(long CounterId, string Name, long ServiceId, bool IsActive, long? CurrentTokenId, int? CurrentNumber, DateOnly? CurrentDate,
    bool Offline, TimeOnly? Opens, TimeOnly? Closes, List<ServiceBreak> Breaks, byte[] Version);
public record CounterHours(bool Offline, TimeOnly? Opens, TimeOnly? Closes,
    [Required, MaxLength(32)] List<ServiceBreak> Breaks, [Required] byte[] Version);
