namespace DigitalQueue.Services;

public sealed class UserService(IAuthService auth, IUserRepository users, ICounterRepository counters) : IUserService
{
    public Task<Account> Create(RegisterRequest request, CancellationToken ct)
    {
        return auth.Create(request, UserRole.Staff, ct);
    }

    public async Task<Account[]> List(CancellationToken ct)
    {
        var assignments = await counters.Assignments(null, ct);
        var lookup = assignments.Where(a => a.IsActive).ToLookup(a => a.StaffUserId, a => a.CounterId);
        return (await users.Staff(ct)).Select(u => Info(u, lookup[u.UserId].ToArray())).ToArray();
    }

    public Task<Account> Status(long staffId, StatusRequest request, CancellationToken ct)
    {
        return Update(staffId, request.IsActive, null, ct);
    }

    public Task<Account> Assign(long staffId, AssignmentRequest request, CancellationToken ct)
    {
        return Update(staffId, null, request.CounterIds.Distinct().ToArray(), ct);
    }

    private static Account Info(User u, long[] ids) => new(u.UserId, u.Name, u.Email, u.Role, u.IsActive, ids);
    private async Task<Account> Update(long id, bool? active, long[]? ids, CancellationToken ct)
    {
        var user = Found(await users.Find(id, ct));
        Require(user.Role == UserRole.Staff, "Not a staff account.", 400);
        var existing = await counters.Assignments(id, ct);
        var current = existing.Where(a => a.IsActive).Select(a => a.CounterId).ToArray();
        if (ids != null)
        {
            Require(user.IsActive && await counters.ActiveCount(null, ids, ct) == ids.Length, "Choose active staff and counters.");
        }
        ids ??= current;
        var removed = active == false ? current : current.Except(ids).ToArray();
        Require(removed.Length == 0 || !await counters.Busy(removed, ct), "Cannot withdraw staff from a busy counter.");
        user.IsActive = active ?? user.IsActive;
        foreach (var assignment in existing)
        {
            var selected = ids.Contains(assignment.CounterId);
            if (selected && !assignment.IsActive)
                assignment.AssignedAtUtc = DateTime.UtcNow;
            assignment.IsActive = selected;
        }
        await counters.UpdateAssignments(ids.Except(existing.Select(a => a.CounterId)).Select(counter => new StaffCounterAssignment { StaffUserId = id, CounterId = counter, AssignedAtUtc = DateTime.UtcNow, IsActive = true }), ct);
        return Info(user, ids);
    }
}
