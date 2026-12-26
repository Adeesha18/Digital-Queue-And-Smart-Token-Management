using System.Security.Claims;
using DigitalQueue.Models.Permissions;

namespace DigitalQueue.Services;

public static class PermissionService
{
    public const string ManageServices = nameof(ManageServices);
    public const string ManageCounters = nameof(ManageCounters);
    public const string ManageStaff = nameof(ManageStaff);
    public const string ReadReports = nameof(ReadReports);
    public const string ReadQueue = nameof(ReadQueue);
    public const string MoveTickets = nameof(MoveTickets);
    public const string BookTokens = nameof(BookTokens);
    public const string CancelTokens = nameof(CancelTokens);

    public static void Configure(AuthorizationOptions options)
    {
        void Add(string name, Func<AccessPermissions, bool> allowed) =>
            options.AddPolicy(name, policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context => allowed(For(context.User))));

        Add(ManageServices, p => p.Services.CanUpdate);
        Add(ManageCounters, p => p.Counters.CanUpdate);
        Add(ManageStaff, p => p.Staff.CanUpdate);
        Add(ReadReports, p => p.Reports.CanRead);
        Add(ReadQueue, p => p.Queue.CanRead);
        Add(MoveTickets, p => p.Queue.CanUpdate);
        Add(BookTokens, p => p.Bookings.CanWrite);
        Add(CancelTokens, p => p.Bookings.CanDelete);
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
