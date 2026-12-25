namespace DigitalQueue.Models.Services;

public record ServiceRequest([Required, StringLength(150)] string Name, [Range(1, int.MaxValue)] int DailyTokenLimit, [Required, MinLength(1), MaxLength(7)] int[] OpenDays);
public record ServiceInfo(long ServiceId, string Name, int DailyTokenLimit, bool IsActive, int[] OpenDays);
public record Availability(DateOnly Date, int Remaining, bool IsOpen);
