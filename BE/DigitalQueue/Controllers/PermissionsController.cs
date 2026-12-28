namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class PermissionsController : ControllerBase
{
    [HttpGet(ApiRoutes.Permissions)]
    public AccessPermissions Get()
    {
        return PermissionService.For(User);
    }
}
