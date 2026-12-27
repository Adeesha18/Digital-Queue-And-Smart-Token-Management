namespace DigitalQueue.Models.Services;

public record Hours(int Day, TimeOnly Opens, TimeOnly Closes, [Required, MaxLength(Limits.Breaks)] List<ServiceBreak> Breaks);
public record ServiceRequest([Required, StringLength(Limits.NameLength)] string Name, [Range(1, int.MaxValue)] int DailyTokenLimit,
    [Required, MaxLength(CalendarRules.DaysPerWeek)] int[] OpenDays,
    [Required, RegularExpression(Patterns.ServicePrefix)] string Prefix,
    [Range(1, CalendarRules.MinutesPerDay)] int EstimatedDurationMinutes, [Required, MaxLength(CalendarRules.DaysPerWeek)] Hours[] Schedule,
    bool Appointments, [StringLength(Limits.DescriptionLength)] string? Description, byte[]? Version,
    bool InheritOrganizationHours = false);
public record ServiceInfo(long ServiceId, string Name, int DailyTokenLimit, bool IsActive, int[] OpenDays,
    long? ServiceProviderId, string? Code, int EstimatedDurationMinutes, string? Prefix, bool Appointments,
    string? Description, Hours[] Schedule, byte[] Version, bool InheritOrganizationHours = false);
public record Availability(DateOnly Date, int Remaining, bool IsOpen, string? HolidayName = null, string? Reason = null);
public record ServicePerformance(long ServiceId, string Name, bool IsActive, int ConfiguredMinutes,
    double? ActualAverageMinutes, int SampleCount, int ActiveCounters, int WaitingCount);

