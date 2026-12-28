using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record OrganizationSettings
{
    [Required, StringLength(Limits.NameLength)]
    public string Name { get; init; } = null!;

    [Required]
    public string Category { get; init; } = null!;

    [StringLength(Limits.DescriptionLength)]
    public string? Description { get; init; }

    [StringLength(Limits.DescriptionLength)]
    public string? Address { get; init; }

    [Phone, StringLength(Limits.PhoneLength)]
    public string? Phone { get; init; }

    [EmailAddress, StringLength(Limits.EmailLength)]
    public string? Email { get; init; }

    [Required]
    public string TimeZoneId { get; init; } = null!;

    [Range(0, Limits.AdvanceDays)]
    public int AdvanceDays { get; init; }

    [Range(1, Limits.TokenDigits)]
    public int Padding { get; init; }

    [RegularExpression(Patterns.OrganizationPrefix)]
    public string? Prefix { get; init; }
    public bool Appointments { get; init; }
    public TimeOnly Opens { get; init; }
    public TimeOnly Closes { get; init; }

    [Required, MinLength(CalendarRules.DaysPerWeek), MaxLength(CalendarRules.DaysPerWeek)]
    public List<WorkingDayItem> WorkingDays { get; init; } = null!;

    [Required, MaxLength(Limits.Holidays)]
    public List<HolidayItem> Holidays { get; init; } = null!;

    [Required]
    public byte[] Version { get; init; } = null!;
}
