using DigitalQueue.Data.Entities;
using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record CounterHours
{
    public bool Offline { get; init; }
    public TimeOnly? Opens { get; init; }
    public TimeOnly? Closes { get; init; }

    [Required, MaxLength(Limits.Breaks)]
    public List<ServiceBreak> Breaks { get; init; } = null!;

    [Required]
    public byte[] Version { get; init; } = null!;
}
