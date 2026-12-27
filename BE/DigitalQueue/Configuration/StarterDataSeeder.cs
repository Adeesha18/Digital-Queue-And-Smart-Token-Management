using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using Organization = DigitalQueue.Data.Entities.ServiceProvider;

namespace DigitalQueue.Configuration;

internal static class StarterDataSeeder
{
    private const string Migration = "20261227160330_ServiceCalendars";
    internal static void Seed(DigitalQueueDbContext db, bool demo)
    {
        if (!db.Database.GetAppliedMigrations().Contains(Migration) || db.ServiceProviders.Any()) return;
        Initialize(db, demo && !db.Services.Any());
        db.SaveChanges();
    }

    internal static async Task SeedAsync(DigitalQueueDbContext db, bool demo, CancellationToken ct)
    {
        if (!(await db.Database.GetAppliedMigrationsAsync(ct)).Contains(Migration) ||
            await db.ServiceProviders.AnyAsync(ct)) return;
        Initialize(db, demo && !await db.Services.AnyAsync(ct));
        await db.SaveChangesAsync(ct);
    }

    private static void Initialize(DigitalQueueDbContext db, bool demo)
    {
        var organization = new Organization
        {
            Name = demo ? "City General Hospital" : "Digital Queue",
            Category = demo ? "Hospital" : "Other", Description = "", IsActive = true
        };
        db.Add(organization);
        if (!demo) return;
        Add("General Consultation", "GEN", 15, desks: 2);
        Add("Dental Consultation", "DEN", 30);
        Add("Laboratory Services", "LAB", 10, 8, 16, 2);
        Add("Pharmacy", "PHA", 5, 9, 18);
        Add("Billing and Payments", "BIL", 5, 9, 18);
        Add("Health Checkup", "HLT", 20);

        void Add(string name, string prefix, int minutes, int start = 9, int end = 17, int desks = 1)
        {
            var service = new Service
            {
                Organization = organization, Name = name, Prefix = prefix, Code = prefix, EstimatedDurationMinutes = minutes,
                IsActive = true, DailyTokenLimit = Math.Min(30, (end - start - 1) * 60 / minutes * desks),
                CreatedAtUtc = DateTime.UtcNow,
                Schedule = Enumerable.Range(0, 7).Select(day => new ServiceSchedule
                {
                    DayOfWeek = (byte)day, IsOpen = true, Opens = new(start, 0), Closes = new(end, 0),
                    Breaks = [new("Lunch", new(start + 4, 0), new(start + 5, 0))]
                }).ToList()
            };
            foreach (int i in Enumerable.Range(1, desks))
                db.Add(new Counter { Service = service, Name = $"{prefix} Counter {i}", IsActive = true });
        }
    }
}
