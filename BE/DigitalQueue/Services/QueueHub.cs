using DigitalQueue.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DigitalQueue.Services;

// No client-supplied group names or ticket ids. SignalR routes invalidations by authenticated user id.
[Authorize]
public sealed class QueueHub(IUserRepository users) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (!long.TryParse(Context.UserIdentifier, out var id) ||
            await users.Find(id, Context.ConnectionAborted) is not { IsActive: true })
        {
            Context.Abort();
            return;
        }
        await base.OnConnectedAsync();
    }
}

public sealed class QueueNotifications(IHubContext<QueueHub> hub, ILogger<QueueNotifications> log)
{
    private readonly HashSet<long> services = [];
    private readonly HashSet<long> owners = [];
    private bool all;

    public void Capture(object? sender, SavingChangesEventArgs args)
    {
        var db = (DigitalQueueDbContext)sender!;
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
            switch (entry.Entity)
            {
                case Token t: services.Add(t.ServiceId); owners.Add(t.UserId); break;
                case Counter c: services.Add(c.ServiceId); break;
                case Service s: services.Add(s.ServiceId); break;
                case DigitalQueue.Data.Entities.ServiceProvider or StaffCounterAssignment: all = true; break;
            }
    }

    public async Task Publish(DigitalQueueDbContext db, DateOnly today)
    {
        if (!all && services.Count == 0) return;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(Defaults.NotificationTimeoutSeconds));
            var affected = db.Tokens.AsNoTracking().Where(t => t.IsActiveBooking && t.BookingDate == today && t.User.IsActive);
            if (!all) affected = affected.Where(t => services.Contains(t.ServiceId));
            owners.UnionWith(await affected.Select(t => t.UserId).Distinct().ToListAsync(timeout.Token));
            if (owners.Count > 0)
                await hub.Clients.Users(owners.Select(id => id.ToString()).ToArray()).SendAsync(ApiMetadata.QueueChanged, timeout.Token);
        }
        catch (Exception ex)
        {
            // A failed notification must never turn a committed booking into an apparent failure.
            log.LogWarning(Messages.RefreshDeferred, ex.GetType().Name);
        }
    }
}
