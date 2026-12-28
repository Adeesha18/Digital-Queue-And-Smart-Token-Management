using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record HolidayItem(
    [Required, StringLength(Limits.HolidayNameLength)] string Name,
    DateOnly Date);
