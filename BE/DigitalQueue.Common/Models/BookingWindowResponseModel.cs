namespace DigitalQueue.Common.Models;

public record BookingWindowResponse(
    DateOnly Today,
    DateOnly LastDate,
    HolidayItem[] Holidays);
