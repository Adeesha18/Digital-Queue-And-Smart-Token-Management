using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DigitalQueue.Services;

public sealed class SettingsStore(DigitalQueueDbContext db, RequestScope scope, ServiceCalendar calendar)
{
    public static void CheckVersion(byte[] current, byte[]? expected) =>
        Require(expected != null && current.SequenceEqual(expected), "Settings changed. Reload before saving.");

    public async Task Audit(string resource, object before, object after, CancellationToken ct)
    {
        db.ConfigurationHistory.Add(new ConfigurationChange
        {
            ActorId = scope.Id, ChangedAtUtc = DateTime.UtcNow, Resource = resource,
            Before = JsonSerializer.Serialize(before), After = JsonSerializer.Serialize(after)
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task ProtectAppointments(Service service, CancellationToken ct, Counter? only = null)
    {
        var query = db.Tokens.Where(t => t.ServiceId == service.ServiceId && t.IsActiveBooking &&
            t.BookingDate >= scope.Today && t.ProviderId != null);
        if (only != null) query = query.Where(t => t.ProviderId == only.CounterId);
        var bookings = await query.Select(t => new { t.ProviderId, t.BookingDate, t.AppointmentTime }).ToListAsync(ct);

        var desks = only == null ? await db.Counters.Where(c => c.ServiceId == service.ServiceId).ToListAsync(ct) : [only];
        foreach (var desk in desks)
        {
            if (desk.IsActive) calendar.ValidateCounter(service, desk);
            foreach (var group in bookings.Where(t => t.ProviderId == desk.CounterId).GroupBy(t => t.BookingDate))
            {
                var slots = calendar.Slots(service, group.Key, desk, existing: true).ToHashSet();
                Require(group.All(t => slots.Contains(t.AppointmentTime!.Value)), "Hours conflict with an existing appointment.");
            }
        }
    }

    public async Task CheckPrefix(Service service, CancellationToken ct)
    {
        var org = scope.Organization.Prefix;
        var prefix = (org.Length == 0 ? "" : org + "-") + service.Prefix;
        Require(!await db.Tokens.AnyAsync(t => t.ServiceId != service.ServiceId && t.BookingDate >= scope.Today &&
            t.DisplayToken != null && EF.Functions.Like(t.DisplayToken, prefix + "[0-9]%"), ct),
            "Another service has already issued tickets with this prefix.");
    }

    public async Task ProtectDates(List<DateOnly> holidays, bool zoneChange, CancellationToken ct)
    {
        var active = db.Tokens.Where(t => t.IsActiveBooking && (t.BookingDate >= scope.Today || t.OccupiesCounter));
        Require(!await active.AnyAsync(t => zoneChange || holidays.Contains(t.BookingDate), ct),
            "Time zone or closure conflicts with active tickets.");
    }

    public void Touch(Service service) => db.Entry(service).Property(s => s.Name).IsModified = true;
    public void Touch(Counter desk) => db.Entry(desk).Property(c => c.Name).IsModified = true;
}
