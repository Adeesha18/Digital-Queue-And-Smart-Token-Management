namespace DigitalQueue.Data.Repositories;

public sealed class SettingsRepository(DigitalQueueDbContext db) : ISettingsRepository
{
    public async Task<Entities.ServiceProvider?> GetOrganization(CancellationToken ct)
    {
        var organization = await db.ServiceProviders
            .OrderBy(provider => provider.ServiceProviderId)
            .FirstOrDefaultAsync(ct);
        if (organization != null)
        {
            await db.Entry(organization).Collection(provider => provider.WorkingDays).LoadAsync(ct);
            await db.Entry(organization).Collection(provider => provider.Holidays).LoadAsync(ct);
        }

        return organization;
    }

    public Task SaveAudit(ConfigurationChange change, CancellationToken ct)
    {
        db.ConfigurationHistory.Add(change);
        return db.SaveChangesAsync(ct);
    }

    public Task<List<AppointmentSummary>> Appointments(AppointmentFilter filter, CancellationToken ct)
    {
        var query = db.Tokens.Where(token => token.ServiceId == filter.ServiceId && token.IsActiveBooking
            && token.BookingDate >= filter.FromDate && token.ProviderId != null);
        if (filter.CounterId != null)
        {
            query = query.Where(token => token.ProviderId == filter.CounterId);
        }

        return Summarize(query).ToListAsync(ct);
    }

    public Task<List<AppointmentSummary>> ActiveBookings(DateOnly today, CancellationToken ct)
    {
        var query = db.Tokens.Where(token => token.IsActiveBooking
            && (token.BookingDate >= today || token.OccupiesCounter));
        return Summarize(query).ToListAsync(ct);
    }

    private static IQueryable<AppointmentSummary> Summarize(IQueryable<Token> tokens)
    {
        return tokens.Select(token => new AppointmentSummary
        {
            ServiceId = token.ServiceId,
            ProviderId = token.ProviderId,
            BookingDate = token.BookingDate,
            AppointmentTime = token.AppointmentTime
        });
    }

    public Task<bool> PrefixInUse(PrefixFilter filter, CancellationToken ct)
    {
        return db.Tokens.AnyAsync(token => token.ServiceId != filter.ServiceId
            && token.BookingDate >= filter.FromDate && token.DisplayToken != null
            && EF.Functions.Like(token.DisplayToken, filter.Prefix + Patterns.IssuedNumberSuffix), ct);
    }

    public Task<List<Service>> ServicesWithSchedules(CancellationToken ct)
    {
        return db.Services.Include(service => service.Schedule).ToListAsync(ct);
    }

    public Task<List<Counter>> Counters(long? serviceId, CancellationToken ct)
    {
        var query = db.Counters.AsQueryable();
        if (serviceId != null)
        {
            query = query.Where(counter => counter.ServiceId == serviceId);
        }

        return query.ToListAsync(ct);
    }

    // Child-only edits must also advance the parent row version.
    public void Touch(Entities.ServiceProvider entity)
    {
        db.Entry(entity).Property(item => item.Name).IsModified = true;
    }

    public void Touch(Service entity)
    {
        db.Entry(entity).Property(item => item.Name).IsModified = true;
    }

    public void Touch(Counter entity)
    {
        db.Entry(entity).Property(item => item.Name).IsModified = true;
    }
}
