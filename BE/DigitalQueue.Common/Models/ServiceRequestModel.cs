using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record ServiceRequest
{
    [Required, StringLength(Limits.NameLength)]
    public string Name { get; init; } = null!;

    [Range(1, int.MaxValue)]
    public int DailyTokenLimit { get; init; }

    [Required, MaxLength(CalendarRules.DaysPerWeek)]
    public int[] OpenDays { get; init; } = null!;

    [Required, RegularExpression(Patterns.ServicePrefix)]
    public string Prefix { get; init; } = null!;

    [Range(1, CalendarRules.MinutesPerDay)]
    public int EstimatedDurationMinutes { get; init; }

    [Required, MaxLength(CalendarRules.DaysPerWeek)]
    public Hours[] Schedule { get; init; } = null!;
    public bool Appointments { get; init; }

    [StringLength(Limits.DescriptionLength)]
    public string? Description { get; init; }
    public byte[]? Version { get; init; }
    public bool InheritOrganizationHours { get; init; }
}
