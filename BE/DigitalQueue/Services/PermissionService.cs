using System.Security.Claims;
using DigitalQueue.Models.Permissions;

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
        return new(
            Services: new(operate || book, admin, admin, admin),
            Queue: new(operate, operate, operate),
            Bookings: new(book, book, false, book || assignedOnly),
            Counters: new(operate, admin, admin, admin),
            Staff: new(admin, admin, admin, admin),
            Reports: new(operate, false, false),
            AssignedOnly: assignedOnly);
    }
}
