using DigitalQueue.Models.Permissions;

namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class PermissionsController : ControllerBase
{
    [HttpGet(ApiRoutes.Permissions)]
    public AccessPermissions Get() => PermissionService.For(User);
}
