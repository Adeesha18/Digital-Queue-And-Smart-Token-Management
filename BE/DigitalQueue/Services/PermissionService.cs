using System.Security.Claims;
namespace DigitalQueue.Services;

public static class PermissionService
{
    public static void Configure(AuthorizationOptions options)
    {
        void Add(string name, Func<AccessPermissions, bool> allowed) =>
            options.AddPolicy(name, policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context => allowed(For(context.User))));

        Add(Policies.ManageServices, p => p.Services.CanUpdate);
        Add(Policies.ManageCounters, p => p.Counters.CanUpdate);
        Add(Policies.ManageStaff, p => p.Staff.CanUpdate);
        Add(Policies.ReadReports, p => p.Reports.CanRead);
        Add(Policies.ReadQueue, p => p.Queue.CanRead);
        Add(Policies.MoveTickets, p => p.Queue.CanUpdate);
        Add(Policies.BookTokens, p => p.Bookings.CanWrite);
        Add(Policies.CancelTokens, p => p.Bookings.CanDelete);
    }

    // Capabilities never replace the live resource checks in RequestScope.
    public static AccessPermissions For(ClaimsPrincipal user)
    {
        var admin = user.IsInRole(nameof(UserRole.Admin));
        var assignedOnly = user.IsInRole(nameof(UserRole.Staff));
        var operate = admin || assignedOnly;
        var book = admin || user.IsInRole(nameof(UserRole.Customer));
        return new AccessPermissions
        {
            Services = new ResourceAccess
            {
                CanRead = operate || book,
                CanWrite = admin,
                CanUpdate = admin,
                CanDelete = admin
            },
            Queue = new ResourceAccess
            {
                CanRead = operate,
                CanWrite = operate,
                CanUpdate = operate
            },
            Bookings = new ResourceAccess
            {
                CanRead = book,
                CanWrite = book,
                CanUpdate = false,
                CanDelete = book || assignedOnly
            },
            Counters = new ResourceAccess
            {
                CanRead = operate,
                CanWrite = admin,
                CanUpdate = admin,
                CanDelete = admin
            },
            Staff = new ResourceAccess
            {
                CanRead = admin,
                CanWrite = admin,
                CanUpdate = admin,
                CanDelete = admin
            },
            Reports = new ResourceAccess
            {
                CanRead = operate,
                CanWrite = false,
                CanUpdate = false
            },
            AssignedOnly = assignedOnly
        };
    }
}
