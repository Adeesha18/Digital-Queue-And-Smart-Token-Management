using DigitalQueue.Models.Permissions;

namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class PermissionsController : ControllerBase
{
    [HttpGet("api/permissions/me")]
    public AccessPermissions Get() => PermissionService.For(User);
}
