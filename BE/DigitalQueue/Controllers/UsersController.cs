namespace DigitalQueue.Controllers;

[ApiController]
[Authorize]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpPost(ApiRoutes.Staff)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Create(RegisterRequest request, CancellationToken cancellationToken)
    {
        return userService.Create(request, cancellationToken);
    }

    [HttpGet(ApiRoutes.Staff)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account[]> List(CancellationToken cancellationToken)
    {
        return userService.List(cancellationToken);
    }

    [HttpPatch(ApiRoutes.StaffStatus)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Status(
        long staffId,
        StatusRequest request,
        CancellationToken cancellationToken)
    {
        return userService.Status(staffId, request, cancellationToken);
    }

    [HttpPut(ApiRoutes.StaffCounters)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Assign(
        long staffId,
        AssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return userService.Assign(staffId, request, cancellationToken);
    }
}
