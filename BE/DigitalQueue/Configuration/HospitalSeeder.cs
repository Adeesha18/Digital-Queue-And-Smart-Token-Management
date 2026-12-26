using DigitalQueue.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DigitalQueue.Configuration;

internal static class HospitalSeeder
{
    private const string HospitalName = "City General Hospital";

    private static readonly (string Name, string Email, UserRole Role, string PasswordSetting)[] Accounts =
    [
        ("Hospital Admin", "HOSPITAL.ADMIN@EXAMPLE.COM", UserRole.Admin, "Admin"),
        ("Hospital Staff 1", "HOSPITAL.STAFF1@EXAMPLE.COM", UserRole.Staff, "Staff1"),
        ("Hospital Staff 2", "HOSPITAL.STAFF2@EXAMPLE.COM", UserRole.Staff, "Staff2"),
        ("Hospital Staff 3", "HOSPITAL.STAFF3@EXAMPLE.COM", UserRole.Staff, "Staff3"),
        ("Default Customer", "CUSTOMER@EXAMPLE.COM", UserRole.Customer, "Customer")
    ];

    private static readonly (string Code, string Name, int Duration)[] Services =
    [
        ("HOSP-001", "General Consultation", 15),
        ("HOSP-002", "Dental Consultation", 30),
        ("HOSP-003", "Eye Checkup", 20),
        ("HOSP-004", "Blood Test", 10),
        ("HOSP-005", "Pharmacy", 5),
        ("HOSP-006", "Billing", 5)
    ];

    internal static async Task SeedAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment() || !app.Configuration.GetValue<bool>("HospitalSeed:Enabled"))
            return;

        var ct = app.Lifetime.ApplicationStopping;
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DigitalQueueDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Serialize Development seed runs across API instances sharing the database.
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'DigitalQueue.HospitalSeed',
                @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50001, 'Could not acquire the hospital seed lock.', 1;
            """, ct);

        var hospital = await db.ServiceProviders.SingleOrDefaultAsync(x => x.Name == HospitalName, ct);
        if (hospital == null)
        {
            hospital = new DigitalQueue.Data.Entities.ServiceProvider
            {
                Name = HospitalName,
                Category = "Healthcare",
                Description = "Hospital providing medical consultation, diagnostic, pharmacy and billing services.",
                IsActive = true
            };
            db.ServiceProviders.Add(hospital);
            await db.SaveChangesAsync(ct);
        }

        // Roles are stored as enum values on Users and enforced by a database check constraint.
        foreach (var account in Accounts)
        {
            if (await db.Users.AnyAsync(x => x.Email == account.Email, ct))
                continue;

            var setting = $"HospitalSeed:Passwords:{account.PasswordSetting}";
            var password = app.Configuration[setting];
            if (string.IsNullOrWhiteSpace(password) || password.Length > 128)
                throw new InvalidOperationException($"Configure {setting} with a nonblank password of at most 128 characters.");

            var user = new User
            {
                Name = account.Name,
                Email = account.Email,
                Role = account.Role,
                ServiceProviderId = account.Role == UserRole.Customer ? null : hospital.ServiceProviderId,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
        }

        foreach (var service in Services)
        {
            if (await db.Services.AnyAsync(x => x.ServiceProviderId == hospital.ServiceProviderId && x.Code == service.Code, ct))
                continue;

            db.Services.Add(new Service
            {
                Name = service.Name,
                Code = service.Code,
                EstimatedDurationMinutes = service.Duration,
                ServiceProviderId = hospital.ServiceProviderId,
                IsActive = true,
                DailyTokenLimit = 30,
                CreatedAtUtc = DateTime.UtcNow,
                Schedule = Enumerable.Range(0, 7)
                    .Select(day => new ServiceSchedule { DayOfWeek = (byte)day, IsOpen = true })
                    .ToList()
            });
        }

        await db.SaveChangesAsync(ct);
        var staff = await db.Users.Where(u => u.ServiceProviderId == hospital.ServiceProviderId
            && u.Role == UserRole.Staff && u.IsActive).OrderBy(u => u.UserId).ToListAsync(ct);
        var departments = await db.Services.Where(s => s.ServiceProviderId == hospital.ServiceProviderId)
            .OrderBy(s => s.Code).ToListAsync(ct);
        for (var i = 0; i < departments.Count && staff.Count > 0; i++)
        {
            var department = departments[i];
            if (!Services.Any(s => s.Code == department.Code) ||
                await db.Counters.AnyAsync(c => c.ServiceId == department.ServiceId, ct))
                continue;
            foreach (var person in staff.Skip(i % staff.Count).Concat(staff).Take(Math.Min(2, staff.Count)))
            {
                db.Counters.Add(new Counter
                {
                    Service = department, Name = person.Name, IsActive = true,
                    Assignments = [new() { Staff = person, IsActive = true, AssignedAtUtc = DateTime.UtcNow }]
                });
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
