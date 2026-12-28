using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record BookingRequest
{
    [Range(1, long.MaxValue)]
    public long ServiceId { get; init; }
    public DateOnly BookingDate { get; init; }
    public long? ProviderId { get; init; }
    public TimeOnly? AppointmentTime { get; init; }
}
