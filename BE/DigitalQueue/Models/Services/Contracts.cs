namespace DigitalQueue.Models.Services;

public record Hours(int Day, TimeOnly Opens, TimeOnly Closes, [Required, MaxLength(32)] List<ServiceBreak> Breaks);
public record ServiceRequest([Required, StringLength(150)] string Name, [Range(1, int.MaxValue)] int DailyTokenLimit,
    [Required, MaxLength(7)] int[] OpenDays,
    [Required, RegularExpression("[A-Za-z]{1,12}")] string Prefix,
    [Range(1, 1440)] int EstimatedDurationMinutes, [Required, MaxLength(7)] Hours[] Schedule,
    bool Appointments, [StringLength(500)] string? Description, byte[]? Version,
    bool InheritOrganizationHours = false);
public record ServiceInfo(long ServiceId, string Name, int DailyTokenLimit, bool IsActive, int[] OpenDays,
    long? ServiceProviderId, string? Code, int EstimatedDurationMinutes, string? Prefix, bool Appointments,
    string? Description, Hours[] Schedule, byte[] Version, bool InheritOrganizationHours = false);
public record Availability(DateOnly Date, int Remaining, bool IsOpen, string? HolidayName = null, string? Reason = null);
public record ServicePerformance(long ServiceId, string Name, bool IsActive, int ConfiguredMinutes,
    double? ActualAverageMinutes, int SampleCount, int ActiveCounters, int WaitingCount);

