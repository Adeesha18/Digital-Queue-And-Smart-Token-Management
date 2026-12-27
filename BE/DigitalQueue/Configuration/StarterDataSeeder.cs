using DigitalQueue.Data;
using Microsoft.EntityFrameworkCore;
using Organization = DigitalQueue.Data.Entities.ServiceProvider;

namespace DigitalQueue.Configuration;

internal static class StarterDataSeeder
{
    internal static void Seed(DigitalQueueDbContext db, bool demo)
    {
        if (!db.Database.GetAppliedMigrations().Any() || db.Database.GetPendingMigrations().Any()) return;
        var organization = db.ServiceProviders
            .Include(p => p.WorkingDays)
            .OrderBy(p => p.ServiceProviderId)
            .FirstOrDefault();
        var hasServices = db.Services.Any();
        if (EnsureSeeded(db, organization, hasServices, demo))
            db.SaveChanges();
    }

    internal static async Task SeedAsync(DigitalQueueDbContext db, bool demo, CancellationToken ct)
    {
        if (!(await db.Database.GetAppliedMigrationsAsync(ct)).Any() ||
            (await db.Database.GetPendingMigrationsAsync(ct)).Any()) return;
        var organization = await db.ServiceProviders
            .Include(p => p.WorkingDays)
            .OrderBy(p => p.ServiceProviderId)
            .FirstOrDefaultAsync(ct);
        var hasServices = await db.Services.AnyAsync(ct);
        if (EnsureSeeded(db, organization, hasServices, demo))
            await db.SaveChangesAsync(ct);
    }

    private static bool EnsureSeeded(DigitalQueueDbContext db, Organization? organization, bool hasServices, bool demo)
    {
        var changed = false;
        if (organization == null)
        {
            organization = new Organization
            {
                Name = demo ? "General Hospital" : "Digital Queue",
                Category = demo ? "Hospital" : "Other",
                Description = "",
                IsActive = true,
                Opens = new(9, 0),
                Closes = new(18, 0),
                WorkingDays = Enumerable.Range(0, 7).Select(day => new OrganizationWorkingDay
                {
                    DayOfWeek = (byte)day,
                    IsOpen = day != 0,
                    Opens = new(9, 0),
                    Closes = new(18, 0)
                }).ToList()
            };
            db.Add(organization);
            changed = true;
        }
        else
        {
            var existingDays = organization.WorkingDays.Select(w => w.DayOfWeek).ToHashSet();
            for (byte day = 0; day < 7; day++)
            {
                if (existingDays.Contains(day)) continue;
                organization.WorkingDays.Add(new OrganizationWorkingDay
                {
                    DayOfWeek = day,
                    IsOpen = day != 0,
                    Opens = organization.Opens,
                    Closes = organization.Closes
                });
                changed = true;
            }
        }

        if (!demo || hasServices) return changed;

        Add("General Consultation", "GEN", 15, 9, 17, 2);
        Add("Dental Consultation", "DEN", 30, 10, 17, 1);
        Add("Laboratory Services", "LAB", 10, 9, 16, 2);
        Add("Pharmacy", "PHA", 5, 9, 18, 1);
        Add("Billing and Payments", "BIL", 5, 9, 18, 1);
        Add("Health Checkup", "HLT", 20, 9, 15, 1);
        return true;

        void Add(string name, string prefix, int minutes, int start, int end, int desks)
        {
            var service = new Service
            {
                Organization = organization,
                Name = name,
                Prefix = prefix,
                Code = prefix,
                EstimatedDurationMinutes = minutes,
                IsActive = true,
                DailyTokenLimit = Math.Min(30, (end - start - 1) * 60 / minutes * desks),
                CreatedAtUtc = DateTime.UtcNow,
                Schedule = Enumerable.Range(0, 7).Select(day => new ServiceSchedule
                {
                    DayOfWeek = (byte)day,
                    IsOpen = day != 0,
                    Opens = new(start, 0),
                    Closes = new(end, 0),
                    Breaks = day != 0 ? [new("Lunch", new(13, 0), new(14, 0))] : []
                }).ToList()
            };
            foreach (int i in Enumerable.Range(1, desks))
                db.Add(new Counter { Service = service, Name = $"{prefix} Counter {i}", IsActive = true });
        }
    }
}
