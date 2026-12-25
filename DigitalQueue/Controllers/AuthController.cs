namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("api/auth/register")]
    [AllowAnonymous]
    public Task<Account> Register(RegisterRequest request, CancellationToken ct) => service.Register(request, ct);

    [HttpPost("api/auth/login")]
    [AllowAnonymous]
    public Task<LoginResponse> Login(LoginRequest request, CancellationToken ct) => service.Login(request, ct);

}
