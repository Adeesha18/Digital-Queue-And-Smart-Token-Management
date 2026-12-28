using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record CounterRequest(
    [Required, StringLength(Limits.CounterNameLength)] string Name,
    [Range(1, long.MaxValue)] long ServiceId);
