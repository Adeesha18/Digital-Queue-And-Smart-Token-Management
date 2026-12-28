namespace DigitalQueue.Controllers;

[ApiController]
[Route(ApiRoutes.Organization)]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class OrganizationController(IOrganizationService organizationService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<OrganizationInfo> PublicInfo()
    {
        return organizationService.PublicInfo();
    }

    [HttpGet(ApiRoutes.OrganizationSettings)]
    public ActionResult<OrganizationSettingsResponse> Settings()
    {
        return organizationService.Settings();
    }

    [HttpPut(ApiRoutes.OrganizationSettings)]
    public Task<OrganizationSettings> Update(
        OrganizationSettings input,
        CancellationToken cancellationToken)
    {
        return organizationService.Update(input, cancellationToken);
    }
}
