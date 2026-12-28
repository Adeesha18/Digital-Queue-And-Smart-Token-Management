using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record Serving(
    string Counter,
    string DisplayToken,
    TokenStatus Status);
