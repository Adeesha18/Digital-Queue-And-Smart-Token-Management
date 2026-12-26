namespace DigitalQueue.Data.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> Find(long id, CancellationToken ct);
    Task<User?> Login(string email, CancellationToken ct);
    Task<bool> HasAdmin(CancellationToken ct);
    Task Add(User user, CancellationToken ct);
    Task<List<User>> Staff(CancellationToken ct);
}
