using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record LoginRequest(
    [Required, EmailAddress, StringLength(Limits.EmailLength)] string Email,
    [Required, StringLength(Limits.PasswordLength)] string Password);
