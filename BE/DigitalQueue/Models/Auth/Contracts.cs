namespace DigitalQueue.Models.Auth;

public record RegisterRequest([Required, StringLength(Limits.NameLength)] string Name, [Required, EmailAddress, StringLength(Limits.EmailLength)] string Email, [Required, StringLength(Limits.PasswordLength, MinimumLength = Limits.MinPasswordLength)] string Password);
public record LoginRequest([Required, EmailAddress, StringLength(Limits.EmailLength)] string Email, [Required, StringLength(Limits.PasswordLength)] string Password);
public record LoginResponse(string AccessToken, UserRole Role);
