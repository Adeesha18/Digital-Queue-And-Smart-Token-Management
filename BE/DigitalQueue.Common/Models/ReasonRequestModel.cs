using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record ReasonRequest(
    [StringLength(Limits.ReasonLength)] string? Reason);
