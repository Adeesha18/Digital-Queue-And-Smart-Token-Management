using Microsoft.AspNetCore.Identity;

namespace DigitalQueue.Services;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher<User> hasher,
    IAccessTokenIssuer tokens) : IAuthService
{
    private static readonly User UnknownUser = new();
    private static readonly string UnknownPasswordHash = new PasswordHasher<User>()
        .HashPassword(UnknownUser, Guid.NewGuid().ToString());

    public Task<Account> Register(RegisterRequest request, CancellationToken ct)
    {
        return Create(request, UserRole.Customer, ct);
    }

    public async Task<Account> Create(RegisterRequest request, UserRole role, CancellationToken ct)
    {
        var email = request.Email.Trim().ToUpperInvariant();
        Require(await users.Login(email, ct) == null, Messages.EmailRegistered);
        if (role == UserRole.Admin)
            Require(!await users.HasAdmin(ct), Messages.AdminExists);
        var user = new User { Name = request.Name.Trim(), Email = email, Role = role, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        await users.Add(user, ct);
        return new Account
        {
            UserId = user.UserId,
            Name = user.Name,
            Email = user.Email,
            Role = role,
            IsActive = true,
            CounterIds = []
        };
    }

    public async Task<LoginResponse> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.Login(request.Email.Trim().ToUpperInvariant(), ct);
        var valid = hasher.VerifyHashedPassword(user ?? UnknownUser, user?.PasswordHash ?? UnknownPasswordHash, request.Password);
        if (user is not { IsActive: true } || valid == PasswordVerificationResult.Failed)
            throw new RequestFailure(StatusCodes.Status401Unauthorized, Messages.InvalidCredentials);
        return new LoginResponse
        {
            AccessToken = tokens.Issue(user),
            Role = user.Role,
            Name = user.Name,
            Email = user.Email
        };
    }
}
