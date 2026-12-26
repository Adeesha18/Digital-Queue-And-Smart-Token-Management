namespace DigitalQueue.Data.Repositories;

public sealed class UserRepository(DigitalQueueDbContext db) : IUserRepository
{
    public Task<User?> Find(long id, CancellationToken ct)
    {
        return db.Users
            .SingleOrDefaultAsync(x => x.UserId == id, ct);
    }

    public Task<User?> Login(string email, CancellationToken ct)
    {
        return db.Users
            .SingleOrDefaultAsync(x => x.Email == email, ct);
    }

    public Task<bool> HasAdmin(CancellationToken ct)
    {
        return db.Users.AnyAsync(x => x.Role == UserRole.Admin, ct);
    }

    public Task Add(User user, CancellationToken ct)
    {
        db.Users.Add(user);
        return db.SaveChangesAsync(ct);
    }

    public Task<List<User>> Staff(CancellationToken ct)
    {
        return db.Users
            .Where(x => x.Role == UserRole.Staff)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
    }


}
