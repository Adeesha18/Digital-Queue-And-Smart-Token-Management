using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record CapacityPreview(
    Hours Hours,
    [Range(1, CalendarRules.MinutesPerDay)] int Minutes,
    long? ServiceId);
