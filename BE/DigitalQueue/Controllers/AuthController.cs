using DigitalQueue.Configuration;
using Microsoft.AspNetCore.RateLimiting;

namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class AuthController(IAuthService service, LoginThrottling throttling) : ControllerBase
{
    [HttpPost("api/auth/register")]
    [AllowAnonymous]
    public Task<Account> Register(RegisterRequest request, CancellationToken ct) => service.Register(request, ct);

    [HttpPost("api/auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting(LoginThrottling.Policy)]
    [SkipRequestTransaction]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        using var lease = throttling.Attempt(HttpContext, request.Email);
        if (!lease.IsAcquired)
        {
            LoginThrottling.SetRetryAfter(HttpContext, lease);
            return Problem(statusCode: 429, title: LoginThrottling.RejectionTitle);
        }

        return await service.Login(request, ct);
    }

}
