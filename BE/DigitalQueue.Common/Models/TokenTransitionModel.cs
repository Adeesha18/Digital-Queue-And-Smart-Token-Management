using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record TokenTransition(TokenStatus Status, long? ActorId, string? Reason = null);
