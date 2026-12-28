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
        return Update(new StaffUpdate(staffId, IsActive: request.IsActive), ct);
    }

    public Task<Account> Assign(long staffId, AssignmentRequest request, CancellationToken ct)
    {
        return Update(new StaffUpdate(staffId, CounterIds: request.CounterIds.Distinct().ToArray()), ct);
    }

    private static Account Info(User u, long[] ids)
    {
        return new Account
        {
            UserId = u.UserId,
            Name = u.Name,
            Email = u.Email,
            Role = u.Role,
            IsActive = u.IsActive,
            CounterIds = ids
        };
    }

    private async Task<Account> Update(StaffUpdate update, CancellationToken ct)
    {
        var (id, active, ids) = update;
        var user = Found(await users.Find(id, ct));
        Require(user.Role == UserRole.Staff, Messages.NotStaff, StatusCodes.Status400BadRequest);
        var existing = await counters.Assignments(id, ct);
        var current = existing.Where(a => a.IsActive).Select(a => a.CounterId).ToArray();
        if (ids != null)
        {
            Require(user.IsActive && await counters.ActiveCount(null, ids, ct) == ids.Length, Messages.InvalidAssignments);
        }
        ids ??= current;
        var removed = active == false ? current : current.Except(ids).ToArray();
        Require(removed.Length == 0 || !await counters.Busy(removed, ct), Messages.BusyAssignment);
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
