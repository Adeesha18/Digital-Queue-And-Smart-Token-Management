namespace DigitalQueue.Models.Auth;

public record RegisterRequest([Required, StringLength(150)] string Name, [Required, EmailAddress, StringLength(254)] string Email, [Required, StringLength(128, MinimumLength = 10)] string Password);
public record LoginRequest([Required, EmailAddress, StringLength(254)] string Email, [Required, StringLength(128)] string Password);
public record LoginResponse(string AccessToken, UserRole Role);
