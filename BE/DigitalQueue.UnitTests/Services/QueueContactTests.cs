using System.Security.Claims;
using System.Text.Json;
using DigitalQueue.Common.Enums;
using DigitalQueue.Common.Models;
using DigitalQueue.Data;
using DigitalQueue.Data.Entities;
using DigitalQueue.Data.Repositories;
using DigitalQueue.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace DigitalQueue.UnitTests.Services;

public class QueueContactTests
{
    private static readonly DateOnly Date = new(2027, 1, 25);

    private static DigitalQueueDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<DigitalQueueDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new DigitalQueueDbContext(options);
        db.Counters.AddRange(
            new Counter { CounterId = 1, ServiceId = 7, IsActive = true, Name = "First" },
            new Counter { CounterId = 2, ServiceId = 7, IsActive = true, Name = "Second" });
        db.StaffCounterAssignments.Add(new StaffCounterAssignment
        {
            StaffUserId = 99, CounterId = 1, IsActive = true
        });
        for (int number = 1; number <= 4; number++)
        {
            db.Tokens.Add(new Token
            {
                ServiceId = 7,
                BookingDate = Date,
                TokenNumber = number,
                ProviderId = number == 2 ? 1 : number == 3 ? 2 : null,
                CounterId = number == 4 ? 2 : null,
                User = new User
                {
                    Name = $"Patient {number}",
                    Email = $"patient{number}@example.org",
                    PasswordHash = "not-for-display"
                }
            });
        }
        db.SaveChanges();
        db.ChangeTracker.Clear();
        return db;
    }

    private static QueueService CreateService(DigitalQueueDbContext db, UserRole role)
    {
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, "99"),
            new Claim(ClaimTypes.Role, role.ToString())
        ], "Test");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        var accessor = new HttpContextAccessor { HttpContext = context };
        var counters = new CounterRepository(db);
        var queue = new QueueRepository(db);
        var scope = new RequestScope(accessor, TimeZoneInfo.Utc, counters, queue);
        return new QueueService(queue, null!, counters, null!, scope, null!, null!);
    }

    [Fact]
    public async Task Admin_SeesContactDetailsWithoutCredentials()
    {
        using var db = CreateDatabase();
        var service = CreateService(db, UserRole.Admin);
        var rows = await service.Daily(7, new QueueQuery(Date, 1), CancellationToken.None);
        Assert.Equal(4, rows.Length);
        Assert.Equal("Patient 1", rows[0].CustomerName);
        Assert.Equal("patient1@example.org", rows[0].CustomerEmail);
        Assert.DoesNotContain("not-for-display", JsonSerializer.Serialize(rows));
    }

    [Fact]
    public async Task Staff_SeesSharedAndAssignedPatientsOnly()
    {
        using var db = CreateDatabase();
        var service = CreateService(db, UserRole.Staff);
        var rows = await service.Daily(7, new QueueQuery(Date, 1), CancellationToken.None);
        Assert.Equal(["Patient 1", "Patient 2"], rows.Select(row => row.CustomerName));
        Assert.Equal("patient2@example.org", rows[1].CustomerEmail);
    }

    [Theory]
    [InlineData(UserRole.Customer, 7)]
    [InlineData(UserRole.Staff, 8)]
    public async Task UnauthorizedQueueAccess_IsForbidden(UserRole role, long serviceId)
    {
        using var db = CreateDatabase();
        var service = CreateService(db, role);
        var error = await Assert.ThrowsAsync<RequestFailure>(() =>
            service.Daily(serviceId, new QueueQuery(Date, 1), CancellationToken.None));
        Assert.Equal(403, error.Status);
    }
}
