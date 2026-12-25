namespace DigitalQueue.Services.Interfaces;

public interface IUserService
{
    Task<Account> Create(RegisterRequest request, CancellationToken ct);
    Task<Account[]> List(CancellationToken ct);
    Task<Account> Status(long staffId, StatusRequest request, CancellationToken ct);
    Task<Account> Assign(long staffId, AssignmentRequest request, CancellationToken ct);
}
