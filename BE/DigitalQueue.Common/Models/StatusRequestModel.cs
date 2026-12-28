using System.ComponentModel.DataAnnotations;
using static DigitalQueue.Common.Constant.AppCostant;

namespace DigitalQueue.Common.Models;

public record StatusRequest(
    [Required] bool? IsActive);
