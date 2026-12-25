namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class UsersController(IUserService service) : ControllerBase
{
    [HttpPost("api/staff")]
    [Authorize(Roles = "Admin")]
    public Task<Account> Create(RegisterRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpGet("api/staff")]
    [Authorize(Roles = "Admin")]
    public Task<Account[]> List(CancellationToken ct) => service.List(ct);

    [HttpPatch("api/staff/{staffId}/status")]
    [Authorize(Roles = "Admin")]
    public Task<Account> Status(long staffId, StatusRequest request, CancellationToken ct) => service.Status(staffId, request, ct);

    [HttpPut("api/staff/{staffId}/counters")]
    [Authorize(Roles = "Admin")]
    public Task<Account> Assign(long staffId, AssignmentRequest request, CancellationToken ct) => service.Assign(staffId, request, ct);

}
