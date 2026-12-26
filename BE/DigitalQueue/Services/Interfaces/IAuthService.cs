namespace DigitalQueue.Services.Interfaces;

public interface IAuthService
{
    Task<Account> Register(RegisterRequest request, CancellationToken ct);
    Task<Account> Create(RegisterRequest request, UserRole role, CancellationToken ct);
    Task<LoginResponse> Login(LoginRequest request, CancellationToken ct);
}
