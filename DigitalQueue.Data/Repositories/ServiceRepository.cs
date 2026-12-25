namespace DigitalQueue.Data.Repositories;

public sealed class ServiceRepository(DigitalQueueDbContext db) : IServiceRepository
{
    public Task<Service?> Find(long id, CancellationToken ct)
    {
        return db.Services
            .Include(x => x.Schedule)
            .SingleOrDefaultAsync(x => x.ServiceId == id, ct);
    }

    public Task<List<Service>> List(bool activeOnly, long? staff, CancellationToken ct)
    {
        return db.Services
            .Include(x => x.Schedule)
            .Where(x => (!activeOnly || x.IsActive) && (staff == null || db.Counters.Any(c => c.ServiceId == x.ServiceId && c.IsActive && c.Assignments.Any(a => a.IsActive && a.StaffUserId == staff))))
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
    }

    public Task Save(Service item, CancellationToken ct)
    {
        if (item.ServiceId == 0)
            db.Services.Add(item);
        return db.SaveChangesAsync(ct);
    }

    public Task<int> Used(long id, DateOnly date, CancellationToken ct)
    {
        return db.Tokens.CountAsync(x => x.ServiceId == id && x.BookingDate == date && x.Status != TokenStatus.Cancelled, ct);
    }

    public Task<Dictionary<DateOnly, int>> Demand(long id, DateOnly today, CancellationToken ct)
    {
        return db.Tokens
            .Where(x => x.ServiceId == id && x.BookingDate >= today && x.Status != TokenStatus.Cancelled)
            .GroupBy(x => x.BookingDate)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Date, x => x.Count, ct);
    }

    public Task<bool> Outstanding(long id, DateOnly today, CancellationToken ct)
    {
        return db.Tokens.AnyAsync(x => x.ServiceId == id && (x.OccupiesCounter || x.BookingDate >= today && x.IsActiveBooking), ct);
    }


}
