namespace DigitalQueue.Data.Repositories;

public sealed class CounterRepository(DigitalQueueDbContext db) : ICounterRepository
{
    public Task<Counter?> Find(long id, CancellationToken ct)
    {
        return db.Counters
            .Include(x => x.Service)
            .Include(x => x.Tokens
            .Where(t => t.OccupiesCounter))
            .SingleOrDefaultAsync(x => x.CounterId == id, ct);
    }

    public Task Save(Counter item, CancellationToken ct)
    {
        if (item.CounterId == 0)
            db.Counters.Add(item);
        return db.SaveChangesAsync(ct);
    }

    public Task<List<Counter>> List(long? service, long? staff, CancellationToken ct)
    {
        return db.Counters
            .Where(x => (service == null || x.ServiceId == service) && (staff == null || x.IsActive && x.Assignments.Any(a => a.StaffUserId == staff && a.IsActive)))
            .Include(x => x.Tokens
            .Where(t => t.OccupiesCounter))
            .OrderBy(x => x.CounterId)
            .ToListAsync(ct);
    }

    public Task<bool> Assigned(CounterAccess filter, CancellationToken ct)
    {
        return db.StaffCounterAssignments.AnyAsync(a => a.StaffUserId == filter.StaffId && a.IsActive && a.Counter.IsActive && a.Counter.ServiceId == filter.ServiceId && (filter.CounterId == null || a.CounterId == filter.CounterId), ct);
    }

    public Task<List<StaffCounterAssignment>> Assignments(long? staff, CancellationToken ct)
    {
        return db.StaffCounterAssignments
            .Where(x => staff == null || x.StaffUserId == staff)
            .ToListAsync(ct);
    }

    public Task<int> ActiveCount(long? service, long[]? ids, CancellationToken ct)
    {
        var query = db.Counters
            .Where(x => x.IsActive && (!service.HasValue || x.ServiceId == service));
        if (ids != null)
            query = query
            .Where(x => ids.Contains(x.CounterId));
        return query.CountAsync(ct);
    }

    public Task<bool> Busy(long[] ids, CancellationToken ct)
    {
        return db.Tokens.AnyAsync(x => x.OccupiesCounter && ids.Contains(x.CounterId!.Value), ct);
    }

    public Task<bool> HasUpcomingAppointments(long counterId, DateOnly fromDate, CancellationToken ct)
    {
        return db.Tokens.AnyAsync(x => x.ProviderId == counterId && x.IsActiveBooking && x.BookingDate >= fromDate, ct);
    }

    public Task UpdateAssignments(IEnumerable<StaffCounterAssignment> added, CancellationToken ct)
    {
        db.StaffCounterAssignments.AddRange(added);
        return db.SaveChangesAsync(ct);
    }
}
