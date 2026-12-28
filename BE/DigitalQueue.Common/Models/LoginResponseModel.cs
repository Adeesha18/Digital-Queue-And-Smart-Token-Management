using DigitalQueue.Common.Enums;

namespace DigitalQueue.Common.Models;

public record LoginResponse(
    string AccessToken,
    UserRole Role);
