using DigitalQueue.Data.Entities;

namespace DigitalQueue.Common.Models;

public record OperatingHours(TimeOnly Opens, TimeOnly Closes, List<ServiceBreak> Breaks);
