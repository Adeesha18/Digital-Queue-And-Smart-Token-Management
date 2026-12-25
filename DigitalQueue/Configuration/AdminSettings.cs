namespace DigitalQueue.Configuration;

internal sealed class AdminSettings
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = "";

    [Required, StringLength(128, MinimumLength = 10)]
    public string Password { get; init; } = "";
}
