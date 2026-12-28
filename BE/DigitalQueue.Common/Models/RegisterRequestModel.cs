using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record RegisterRequest(
    [Required, StringLength(Limits.NameLength)] string Name,
    [Required, EmailAddress, StringLength(Limits.EmailLength)] string Email,
    [Required, StringLength(Limits.PasswordLength, MinimumLength = Limits.MinPasswordLength)] string Password);
