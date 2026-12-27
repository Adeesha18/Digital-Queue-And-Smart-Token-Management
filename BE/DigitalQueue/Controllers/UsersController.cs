namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class UsersController(IUserService service) : ControllerBase
{
    [HttpPost(ApiRoutes.Staff)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Create(RegisterRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpGet(ApiRoutes.Staff)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account[]> List(CancellationToken ct) => service.List(ct);

    [HttpPatch(ApiRoutes.StaffStatus)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Status(long staffId, StatusRequest request, CancellationToken ct) => service.Status(staffId, request, ct);

    [HttpPut(ApiRoutes.StaffCounters)]
    [Authorize(Policy = Policies.ManageStaff)]
    public Task<Account> Assign(long staffId, AssignmentRequest request, CancellationToken ct) => service.Assign(staffId, request, ct);

}
