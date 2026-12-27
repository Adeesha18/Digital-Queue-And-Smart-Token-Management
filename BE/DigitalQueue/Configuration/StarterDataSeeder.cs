using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using ServiceProviderEntity = DigitalQueue.Data.Entities.ServiceProvider;

namespace DigitalQueue.Configuration;

internal static class StarterDataSeeder
{
    private const string ProviderSchemaMigration = "20261225135605_AddServiceProviders";
    private const string ExampleProviderName = "City General Hospital";

    private static readonly (string Code, string Name, int Duration, string[] Counters)[] Services =
    [
        ("HOSP-001", "General Consultation", 15, ["Consultation Room 1", "Consultation Room 2"]),
        ("HOSP-002", "Dental Consultation", 30, ["Dental Room 1"]),
        ("HOSP-003", "Eye Checkup", 20, ["Vision Screening Room 1"]),
        ("HOSP-004", "Blood Test", 10, ["Sample Collection 1", "Sample Collection 2"]),
        ("HOSP-005", "Pharmacy", 5, ["Prescription Pickup 1", "Prescription Pickup 2"]),
        ("HOSP-006", "Billing", 5, ["Billing Desk 1", "Billing Desk 2"])
    ];

    internal static void Seed(DigitalQueueDbContext db)
    {
        if (!db.Database.GetAppliedMigrations().Contains(ProviderSchemaMigration))
            return;

        var exampleProvider = db.ServiceProviders.SingleOrDefault(provider => provider.Name == ExampleProviderName);
        if (exampleProvider is null)
        {
            exampleProvider = CreateExampleProvider(db);
            db.SaveChanges();
        }

        var services = GetProviderServices(db, exampleProvider.ServiceProviderId).ToList();
        var counters = GetProviderCounters(db, exampleProvider.ServiceProviderId).ToList();
        AddMissingServicesAndCounters(db, exampleProvider.ServiceProviderId, services, counters);
        db.SaveChanges();
    }

    internal static async Task SeedAsync(DigitalQueueDbContext db, CancellationToken cancellationToken)
    {
        var appliedMigrations = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
        if (!appliedMigrations.Contains(ProviderSchemaMigration))
            return;

        var exampleProvider = await db.ServiceProviders.SingleOrDefaultAsync(provider => provider.Name == ExampleProviderName, cancellationToken);
        if (exampleProvider is null)
        {
            exampleProvider = CreateExampleProvider(db);
            await db.SaveChangesAsync(cancellationToken);
        }

        var services = await GetProviderServices(db, exampleProvider.ServiceProviderId).ToListAsync(cancellationToken);
        var counters = await GetProviderCounters(db, exampleProvider.ServiceProviderId).ToListAsync(cancellationToken);
        AddMissingServicesAndCounters(db, exampleProvider.ServiceProviderId, services, counters);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ServiceProviderEntity CreateExampleProvider(DigitalQueueDbContext db)
    {
        var exampleProvider = new ServiceProviderEntity
        {
            Name = ExampleProviderName,
            Category = "Healthcare",
            Description = "Hospital providing medical consultation, diagnostic, pharmacy and billing services.",
            IsActive = true
        };
        db.ServiceProviders.Add(exampleProvider);
        return exampleProvider;
    }

    private static IQueryable<Service> GetProviderServices(DigitalQueueDbContext db, long providerId) =>
        db.Services.Where(service => service.ServiceProviderId == providerId && service.Code != null);

    private static IQueryable<Counter> GetProviderCounters(DigitalQueueDbContext db, long providerId) =>
        db.Counters.AsNoTracking().Where(counter => counter.Service.ServiceProviderId == providerId);

    private static void AddMissingServicesAndCounters(
        DigitalQueueDbContext db, long providerId, List<Service> existingServices, List<Counter> existingCounters)
    {
        var servicesByCode = existingServices.ToLookup(service => service.Code, StringComparer.OrdinalIgnoreCase);
        var countersByService = existingCounters.ToLookup(counter => counter.ServiceId);
        foreach (var starter in Services)
        {
            var service = servicesByCode[starter.Code].FirstOrDefault();
            var counterNames = service is null
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : countersByService[service.ServiceId].Select(counter => counter.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (service is null)
            {
                service = new Service
                {
                    Name = starter.Name,
                    Code = starter.Code,
                    EstimatedDurationMinutes = starter.Duration,
                    ServiceProviderId = providerId,
                    IsActive = true,
                    DailyTokenLimit = 30,
                    CreatedAtUtc = DateTime.UtcNow,
                    Schedule = Enumerable.Range(0, 7)
                        .Select(day => new ServiceSchedule { DayOfWeek = (byte)day, IsOpen = true })
                        .ToList()
                };
                db.Services.Add(service);
            }

            foreach (var name in starter.Counters)
            {
                if (counterNames.Add(name))
                    db.Counters.Add(new Counter { Service = service, Name = name, IsActive = true });
            }
        }
    }
}
