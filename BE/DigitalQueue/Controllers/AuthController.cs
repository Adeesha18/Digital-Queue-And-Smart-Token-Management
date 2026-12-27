using DigitalQueue.Configuration;
using Microsoft.AspNetCore.RateLimiting;

namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class AuthController(IAuthService service, LoginThrottling throttling) : ControllerBase
{
    [HttpPost(ApiRoutes.Register)]
    [AllowAnonymous]
    public Task<Account> Register(RegisterRequest request, CancellationToken ct) => service.Register(request, ct);

    [HttpPost(ApiRoutes.Login)]
    [AllowAnonymous]
    [EnableRateLimiting(Policies.Login)]
    [SkipRequestTransaction]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        using var lease = throttling.Attempt(HttpContext, request.Email);
        if (!lease.IsAcquired)
        {
            LoginThrottling.SetRetryAfter(HttpContext, lease);
            return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: Messages.LoginThrottled);
        }

        return await service.Login(request, ct);
    }

}
