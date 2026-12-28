using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record WorkingDayItem
{
    [Range(0, CalendarRules.LastWeekday)]
    public byte Day { get; init; }
    public bool IsOpen { get; init; }
    public TimeOnly Opens { get; init; }
    public TimeOnly Closes { get; init; }
}
