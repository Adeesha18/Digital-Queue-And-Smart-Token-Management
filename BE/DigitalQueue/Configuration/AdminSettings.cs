namespace DigitalQueue.Configuration;

internal sealed class AdminSettings
{
    [Required, StringLength(Limits.NameLength)]
    public string Name { get; init; } = Defaults.Administrator;

    [Required, EmailAddress, StringLength(Limits.EmailLength)]
    public string Email { get; init; } = "";

    [Required, StringLength(Limits.PasswordLength, MinimumLength = Limits.MinPasswordLength)]
    public string Password { get; init; } = "";
}
