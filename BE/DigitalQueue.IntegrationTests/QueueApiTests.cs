using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using DigitalQueue.Common.Enums;
using DigitalQueue.Configuration;
using DigitalQueue.Data;
using DigitalQueue.Data.Entities;
using DigitalQueue.Models.Services;
using DigitalQueue.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DigitalQueue.IntegrationTests;

[TestClass]
public sealed class QueueApiTests
{
    private readonly FailAfterSave fault = new();
    private readonly DateOnly date = DateOnly.FromDateTime(DateTime.UtcNow);
    private WebApplication? app;
    private HttpClient client = null!;
    private DbContextOptions<DigitalQueueDbContext> dbOptions = null!;
    private bool databaseReady;
    private Service service = null!;
    private Counter firstCounter = null!;
    private Counter secondCounter = null!;
    private User firstCustomer = null!;
    private User secondCustomer = null!;
    private User staff = null!;
    private readonly string password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    [TestMethod]
    public async Task AdminCanManageServiceAndDisabledServicesDisappearForCustomers()
    {
        await Seed(5, 0);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var admin = Account("ADMIN", UserRole.Admin);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        var adminHeader = new AuthenticationHeaderValue("Bearer", await SignIn(admin));
        var customerHeader = new AuthenticationHeaderValue("Bearer", await SignIn(firstCustomer));
        client.DefaultRequestHeaders.Authorization = adminHeader;
        var request = new ServiceRequest("Consultation", 10, [1, 2]);
        var created = await client.PostAsJsonAsync("api/services", request);
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<ServiceInfo>())!.ServiceId;
        var path = $"api/services/{id}";
        (await client.PutAsJsonAsync(path, request with { Name = "Updated" })).EnsureSuccessStatusCode();
        foreach (var active in new[] { false, true })
        {
            client.DefaultRequestHeaders.Authorization = adminHeader;
            (await client.PatchAsJsonAsync(path + "/status", new { isActive = active })).EnsureSuccessStatusCode();
            client.DefaultRequestHeaders.Authorization = customerHeader;
            var list = await client.GetFromJsonAsync<ServiceInfo[]>("api/services");
            Assert.AreEqual(active, list!.Any(s => s.ServiceId == id && s.Name == "Updated"));
            Assert.AreEqual(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(path, request)).StatusCode);
        }
    }

    [TestMethod]
    public async Task PermissionsAndOwnershipFollowLiveAssignments()
    {
        await Seed(5, 1);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var admin = Account("ADMIN", UserRole.Admin);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        var id = (await db.Tokens.SingleAsync()).TokenId;
        client.DefaultRequestHeaders.Authorization = new("Bearer", await SignIn(secondCustomer));
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.GetAsync($"api/tokens/{id}/history")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"api/tokens/{id}/cancel", new { })).StatusCode);

        client.DefaultRequestHeaders.Authorization = new("Bearer", await SignIn(staff));
        var permissions = await client.GetFromJsonAsync<DigitalQueue.Models.Permissions.AccessPermissions>("api/permissions/me");
        Assert.IsTrue(permissions!.AssignedOnly && permissions.Queue.CanUpdate && !permissions.Services.CanUpdate);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("api/services", new { })).StatusCode);
        await db.StaffCounterAssignments.ExecuteUpdateAsync(set => set.SetProperty(a => a.IsActive, false));
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.GetAsync($"api/services/{service.ServiceId}/queue?date={date:yyyy-MM-dd}")).StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Call(firstCounter), new { })).StatusCode);

        client.DefaultRequestHeaders.Authorization = new("Bearer", await SignIn(admin));
        Assert.AreEqual(HttpStatusCode.OK, (await client.PostAsJsonAsync(Call(firstCounter), new { })).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await client.PostAsJsonAsync($"api/tokens/{id}/start", new { })).StatusCode);
    }

    [TestMethod]
    public async Task HospitalSeedAuthenticatesAccountsAndPreservesExistingRecords()
    {
        const string demoPassword = "Admin";
        var application = app!;
        application.Configuration["HospitalSeed:Enabled"] = "true";
        foreach (var account in new[] { "Admin", "Staff1", "Staff2", "Staff3", "Customer" })
            application.Configuration[$"HospitalSeed:Passwords:{account}"] = demoPassword;

        await HospitalSeeder.SeedAsync(application);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var hospital = await db.ServiceProviders.SingleAsync();
        Assert.AreEqual("City General Hospital", hospital.Name);
        Assert.AreEqual("Healthcare", hospital.Category);
        Assert.IsTrue(hospital.IsActive);

        var accounts = new (string Email, UserRole Role)[]
        {
            ("hospital.admin@example.com", UserRole.Admin),
            ("hospital.staff1@example.com", UserRole.Staff),
            ("hospital.staff2@example.com", UserRole.Staff),
            ("hospital.staff3@example.com", UserRole.Staff),
            ("customer@example.com", UserRole.Customer)
        };
        foreach (var (email, role) in accounts)
            await SignIn(new User { Email = email, Role = role }, demoPassword);

        var customerToken = await SignIn(new User { Email = accounts[^1].Email, Role = UserRole.Customer }, demoPassword);
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/services");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        using var response = await client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var services = (await response.Content.ReadFromJsonAsync<ServiceInfo[]>())!;
        CollectionAssert.AreEqual(new[] { "HOSP-001", "HOSP-002", "HOSP-003", "HOSP-004", "HOSP-005", "HOSP-006" },
            services.Select(x => x.Code).Order().ToArray());
        CollectionAssert.AreEqual(new int?[] { 15, 30, 20, 10, 5, 5 },
            services.OrderBy(x => x.Code).Select(x => x.EstimatedDurationMinutes).ToArray());
        Assert.IsTrue(services.All(x => x.IsActive && x.ServiceProviderId == hospital.ServiceProviderId));

        var admin = await db.Users.SingleAsync(x => x.Role == UserRole.Admin);
        var consultation = await db.Services.SingleAsync(x => x.Code == "HOSP-001");
        admin.Name = "Local Administrator";
        consultation.DailyTokenLimit = 42;
        await db.SaveChangesAsync();
        application.Configuration["HospitalSeed:Passwords:Admin"] = "unused replacement password";

        await HospitalSeeder.SeedAsync(application);
        db.ChangeTracker.Clear();
        Assert.AreEqual(1, await db.ServiceProviders.CountAsync());
        Assert.AreEqual(6, await db.Services.CountAsync());
        Assert.AreEqual(5, await db.Users.CountAsync());
        Assert.AreEqual(4, await db.Users.CountAsync(x => x.Role != UserRole.Customer && x.ServiceProviderId == hospital.ServiceProviderId));
        Assert.IsNull((await db.Users.SingleAsync(x => x.Role == UserRole.Customer)).ServiceProviderId);
        Assert.AreEqual("Local Administrator", (await db.Users.SingleAsync(x => x.Role == UserRole.Admin)).Name);
        Assert.AreEqual(42, (await db.Services.SingleAsync(x => x.Code == "HOSP-001")).DailyTokenLimit);
        await SignIn(new User { Email = accounts[0].Email, Role = UserRole.Admin }, demoPassword);
    }

    [TestInitialize]
    public async Task Start()
    {
        var configured = Environment.GetEnvironmentVariable("DIGITALQUEUE_TEST_SQL");
        if (string.IsNullOrWhiteSpace(configured))
            Assert.Inconclusive("Set DIGITALQUEUE_TEST_SQL to a SQL Server connection allowed to create a disposable database.");

        var sql = new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = $"DigitalQueueTests_{Guid.NewGuid():N}",
            ConnectTimeout = 10
        };
        dbOptions = new DbContextOptionsBuilder<DigitalQueueDbContext>()
            .UseSqlServer(sql.ConnectionString).Options;
        await using var db = new DigitalQueueDbContext(dbOptions);
        // Cleanup is safe even when a migration fails partway through database creation.
        databaseReady = true;
        await db.Database.MigrateAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(Program).Assembly.GetName().Name,
            EnvironmentName = "Development"
        });
        builder.Configuration["ConnectionStrings:DigitalQueue"] = sql.ConnectionString;
        builder.Configuration["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        builder.Configuration["Jwt:Issuer"] = "DigitalQueueTests";
        builder.Configuration["Jwt:Audience"] = "DigitalQueueTests";
        builder.Configuration["Jwt:AccessTokenExpirationMinutes"] = "5";
        builder.Configuration["FacilityTimeZone"] = "UTC";
        builder.Configuration["LoginRateLimit:WindowSeconds"] = "5";
        builder.Configuration["Urls"] = "http://127.0.0.1:0";
        builder.Services.AddSingleton<IInterceptor>(fault);
        app = Program.BuildApplication(builder);
        await app.StartAsync();
        client = new() { BaseAddress = new Uri(app.Urls.Single()) };
    }

    [TestCleanup]
    public async Task Stop()
    {
        client?.Dispose();
        try
        {
            if (app != null)
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        }
        finally
        {
            if (databaseReady)
            {
                await using var db = new DigitalQueueDbContext(dbOptions);
                await db.Database.EnsureDeletedAsync();
            }
        }
    }

    [TestMethod]
    public async Task LastSlotRaceCommitsOneBookingAndSequence()
    {
        await Seed(capacity: 1, waiting: 0);
        var first = await SignIn(firstCustomer);
        var second = await SignIn(secondCustomer);
        await Race("api/tokens", first, "api/tokens", second, new { service.ServiceId, BookingDate = date });

        await using var db = new DigitalQueueDbContext(dbOptions);
        var token = await db.Tokens.Include(t => t.History).SingleAsync();
        Assert.AreEqual(TokenStatus.Waiting, token.Status);
        Assert.IsTrue(token.IsActiveBooking);
        Assert.IsFalse(token.OccupiesCounter);
        Assert.AreEqual(1, token.TokenNumber);
        Assert.AreEqual(1, (await db.TokenSequence.SingleAsync()).LastTokenNumber);
        Assert.AreEqual(TokenStatus.Waiting, token.History.Single().NewStatus);
    }

    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CallNextRaceCommitsOneFifoClaim(bool differentCounters)
    {
        await Seed(capacity: 2, waiting: differentCounters ? 1 : 2);
        var bearer = await SignIn(staff);
        var otherCounter = differentCounters ? secondCounter : firstCounter;
        await Race(Call(firstCounter), bearer, Call(otherCounter), bearer, new { });

        await using var db = new DigitalQueueDbContext(dbOptions);
        var tokens = await db.Tokens.Include(t => t.History).OrderBy(t => t.TokenNumber).ToListAsync();
        Assert.AreEqual(differentCounters ? 1 : 2, tokens.Count);
        var claimed = tokens.Single(t => t.OccupiesCounter);
        Assert.AreEqual(1, claimed.TokenNumber);
        Assert.AreEqual(TokenStatus.Called, claimed.Status);
        Assert.IsTrue(claimed.CounterId == firstCounter.CounterId || claimed.CounterId == otherCounter.CounterId);
        var entry = claimed.History.Single(h => h.NewStatus == TokenStatus.Called);
        Assert.AreEqual(TokenStatus.Waiting, entry.OldStatus);
        Assert.AreEqual(claimed.CounterId, entry.CounterId);
        Assert.AreEqual(staff.UserId, entry.ChangedByUserId);
        Assert.AreEqual(2, claimed.History.Count);
        foreach (var waiting in tokens.Skip(1))
        {
            Assert.AreEqual(TokenStatus.Waiting, waiting.Status);
            Assert.IsNull(waiting.CounterId);
            Assert.AreEqual(1, waiting.History.Count);
        }
        Assert.AreEqual(tokens.Count, (await db.TokenSequence.SingleAsync()).LastTokenNumber);
    }

    [TestMethod]
    public async Task FailureAfterSaveRollsBackTokenHistoryAndSequence()
    {
        await Seed(capacity: 1, waiting: 0);
        var bearer = await SignIn(firstCustomer);
        var booking = new { service.ServiceId, BookingDate = date };
        fault.Arm();
        using var failed = await Post("api/tokens", bearer, booking);
        Assert.AreEqual(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.AreEqual(1, fault.FailureCount);

        await using var db = new DigitalQueueDbContext(dbOptions);
        Assert.AreEqual(0, await db.Tokens.CountAsync());
        Assert.AreEqual(0, await db.QueueHistory.CountAsync());
        Assert.AreEqual(0, await db.TokenSequence.CountAsync());

        using var retry = await Post("api/tokens", bearer, booking);
        Assert.AreEqual(HttpStatusCode.OK, retry.StatusCode);
        Assert.AreEqual(1, (await db.Tokens.SingleAsync()).TokenNumber);
        Assert.AreEqual(1, (await db.TokenSequence.SingleAsync()).LastTokenNumber);
        Assert.AreEqual(TokenStatus.Waiting, (await db.QueueHistory.SingleAsync()).NewStatus);
    }

    [TestMethod]
    public async Task LoginThrottlesKnownAndUnknownAccountsAndRecovers()
    {
        await Seed(capacity: 1, waiting: 0);
        var wrongPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        foreach (var email in new[] { firstCustomer.Email, "unknown@example.test" })
        {
            for (var i = 0; i < 5; i++)
            {
                using var rejected = await client.PostAsJsonAsync("api/auth/login", new { email, password = wrongPassword });
                Assert.AreEqual(HttpStatusCode.Unauthorized, rejected.StatusCode);
                Assert.AreEqual("Invalid credentials.", (await rejected.Content.ReadFromJsonAsync<Problem>())?.Title);
            }
            using var throttled = await client.PostAsJsonAsync("api/auth/login",
                new { email = email.ToLowerInvariant(), password = wrongPassword });
            Assert.AreEqual(HttpStatusCode.TooManyRequests, throttled.StatusCode);
            Assert.AreEqual("Too many login attempts. Try again later.", (await throttled.Content.ReadFromJsonAsync<Problem>())?.Title);
            Assert.IsTrue(throttled.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        }
        await SignIn(secondCustomer);
        await Task.Delay(TimeSpan.FromSeconds(6));
        await SignIn(firstCustomer);
    }

    [TestMethod]
    public async Task LoginLimitsRequestsByAddressBeforeModelValidation()
    {
        for (var i = 0; i < 30; i++)
        {
            using var invalid = await client.PostAsJsonAsync("api/auth/login", new { });
            Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        using var throttled = await client.PostAsJsonAsync("api/auth/login", new { });
        Assert.AreEqual(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.IsTrue(throttled.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }

    [TestMethod]
    public async Task SwaggerDocumentIsServed()
    {
        using var response = await client.GetAsync("swagger/v1/swagger.json");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task AppointmentReservesOnlyTheSelectedProviderAndTime()
    {
        await Seed(5, 0);
        var first = await SignIn(firstCustomer);
        var second = await SignIn(secondCustomer);
        var booking = new { service.ServiceId, BookingDate = date.AddDays(7), ProviderId = firstCounter.CounterId, AppointmentTime = "10:00:00" };
        using var booked = await Post("api/tokens", first, booking);
        booked.EnsureSuccessStatusCode();
        using var catalog = new HttpRequestMessage(HttpMethod.Get, $"api/services/{service.ServiceId}/providers?date={booking.BookingDate:yyyy-MM-dd}");
        catalog.Headers.Authorization = new AuthenticationHeaderValue("Bearer", second);
        using var response = await client.SendAsync(catalog);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var provider = json.GetProperty("providers").EnumerateArray()
            .Single(p => p.GetProperty("counterId").GetInt64() == firstCounter.CounterId);
        Assert.IsFalse(provider.GetProperty("slots").EnumerateArray().Any(s => s.GetString() == booking.AppointmentTime));
        using var conflict = await Post("api/tokens", second, booking);
        Assert.AreEqual(HttpStatusCode.Conflict, conflict.StatusCode);
        using var other = await Post("api/tokens", second, booking with { ProviderId = secondCounter.CounterId });
        other.EnsureSuccessStatusCode();
    }

    [TestMethod]
    public async Task CallNextRespectsProviderAndSharedQueue()
    {
        await Seed(5, 2);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var reserved = await db.Tokens.SingleAsync(t => t.TokenNumber == 1);
        reserved.ProviderId = firstCounter.CounterId;
        reserved.AppointmentTime = new TimeOnly(9, 0);
        await db.SaveChangesAsync();
        var bearer = await SignIn(staff);
        using var call = await Post($"api/counters/{secondCounter.CounterId}/call-next", bearer, new { });
        call.EnsureSuccessStatusCode();
        db.ChangeTracker.Clear();
        Assert.AreEqual(TokenStatus.Waiting, (await db.Tokens.SingleAsync(t => t.TokenNumber == 1)).Status);
        Assert.AreEqual(secondCounter.CounterId, (await db.Tokens.SingleAsync(t => t.TokenNumber == 2)).CounterId);
    }

    [TestMethod]
    [DataRow(-7)]
    [DataRow(7)]
    public async Task ProviderReservationDoesNotPreventStaffDeactivation(int daysFromToday)
    {
        await Seed(5, 1);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var token = await db.Tokens.SingleAsync();
        token.BookingDate = date.AddDays(daysFromToday);
        token.ProviderId = firstCounter.CounterId;
        token.AppointmentTime = new TimeOnly(10, 0);
        var admin = Account("ADMIN", UserRole.Admin);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        using var request = new HttpRequestMessage(HttpMethod.Patch, $"api/staff/{staff.UserId}/status")
        {
            Content = JsonContent.Create(new { IsActive = false })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await SignIn(admin));
        using var response = await client.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsFalse(await db.Users.Where(u => u.UserId == staff.UserId).Select(u => u.IsActive).SingleAsync());
    }

    [TestMethod]
    public async Task SharedQueuePositionIncludesEarlierReservationsAtBothCounters()
    {
        await Seed(5, 2);
        await using var db = new DigitalQueueDbContext(dbOptions);
        var earlier = await db.Tokens.OrderBy(t => t.TokenNumber).ToArrayAsync();
        earlier[0].ProviderId = firstCounter.CounterId;
        earlier[1].ProviderId = secondCounter.CounterId;
        earlier[0].AppointmentTime = earlier[1].AppointmentTime = new TimeOnly(10, 0);
        var sharedCustomer = Account("SHARED", UserRole.Customer);
        var shared = new Token { User = sharedCustomer, ServiceId = service.ServiceId, BookingDate = date, TokenNumber = 3, IssuedAtUtc = DateTime.UtcNow };
        db.Users.Add(sharedCustomer);
        await db.SaveChangesAsync();
        Rules.Change(shared, TokenStatus.Waiting, sharedCustomer.UserId);
        db.Tokens.Add(shared);
        await db.SaveChangesAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/tokens/{shared.TokenId}/position");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await SignIn(sharedCustomer));
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var position = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.AreEqual(3, position.GetProperty("position").GetInt32());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ProviderCatalogOmitsSlotsWhenServiceIsClosedOrFull(bool isOpen)
    {
        await Seed(1, 0);
        var bookingDate = date.AddDays(isOpen ? 7 : 1);
        var bearer = await SignIn(firstCustomer);
        if (isOpen)
        {
            using var booked = await Post("api/tokens", bearer, new { service.ServiceId, BookingDate = bookingDate });
            booked.EnsureSuccessStatusCode();
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/services/{service.ServiceId}/providers?date={bookingDate:yyyy-MM-dd}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var catalog = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.AreEqual(isOpen, catalog.GetProperty("isOpen").GetBoolean());
        Assert.AreEqual(0, catalog.GetProperty("remaining").GetInt32());
        var providers = catalog.GetProperty("providers");
        Assert.AreEqual(2, providers.GetArrayLength());
        foreach (var provider in providers.EnumerateArray())
            Assert.AreEqual(0, provider.GetProperty("slots").GetArrayLength());
    }

    private async Task Seed(int capacity, int waiting)
    {
        await using var db = new DigitalQueueDbContext(dbOptions);
        service = new() { Name = "Test Service", IsActive = true, DailyTokenLimit = capacity, CreatedAtUtc = DateTime.UtcNow };
        service.Schedule.Add(new() { DayOfWeek = (byte)date.DayOfWeek, IsOpen = true });
        firstCounter = new() { Service = service, Name = "First", IsActive = true };
        secondCounter = new() { Service = service, Name = "Second", IsActive = true };
        firstCustomer = Account("FIRST", UserRole.Customer);
        secondCustomer = Account("SECOND", UserRole.Customer);
        staff = Account("STAFF", UserRole.Staff);
        db.AddRange(service, firstCounter, secondCounter, firstCustomer, secondCustomer, staff);
        db.StaffCounterAssignments.AddRange(
            new() { Staff = staff, Counter = firstCounter, IsActive = true, AssignedAtUtc = DateTime.UtcNow },
            new() { Staff = staff, Counter = secondCounter, IsActive = true, AssignedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();

        for (var number = 1; number <= waiting; number++)
        {
            var user = number == 1 ? firstCustomer : secondCustomer;
            var token = new Token { User = user, Service = service, BookingDate = date, TokenNumber = number, IssuedAtUtc = DateTime.UtcNow };
            Rules.Change(token, TokenStatus.Waiting, user.UserId);
            db.Tokens.Add(token);
        }
        if (waiting > 0)
            db.TokenSequence.Add(new() { Service = service, BookingDate = date, LastTokenNumber = waiting });
        await db.SaveChangesAsync();
    }

    private User Account(string name, UserRole role)
    {
        var user = new User { Name = name, Email = $"{name}@EXAMPLE.TEST", Role = role, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }

    private async Task<string> SignIn(User user, string? suppliedPassword = null)
    {
        using var response = await client.PostAsJsonAsync("api/auth/login", new { user.Email, password = suppliedPassword ?? password });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        var body = (await response.Content.ReadFromJsonAsync<LoginPayload>())!;
        Assert.AreEqual(user.Role.ToString(), body.Role);
        return body.AccessToken;
    }

    private static string Call(Counter counter) => $"api/counters/{counter.CounterId}/call-next";

    private async Task Race(string firstPath, string first, string secondPath, string second, object body)
    {
        var firstRequest = Post(firstPath, first, body);
        var secondRequest = Post(secondPath, second, body);
        using var firstResponse = await firstRequest;
        using var secondResponse = await secondRequest;
        CollectionAssert.AreEquivalent(new[] { HttpStatusCode.OK, HttpStatusCode.Conflict },
            new[] { firstResponse.StatusCode, secondResponse.StatusCode });
        var conflict = firstResponse.IsSuccessStatusCode ? secondResponse : firstResponse;
        Assert.IsFalse(string.IsNullOrWhiteSpace((await conflict.Content.ReadFromJsonAsync<Problem>())?.Title));
    }

    private async Task<HttpResponseMessage> Post(string path, string token, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private sealed record LoginPayload(string AccessToken, string Role);
    private sealed record Problem(string Title);

    private sealed class FailAfterSave : SaveChangesInterceptor
    {
        private int armed;
        public int FailureCount { get; private set; }
        public void Arm() => Interlocked.Exchange(ref armed, 1);

        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref armed, 0) == 1)
            {
                FailureCount++;
                throw new InvalidOperationException("Injected after SQL writes and before request commit.");
            }
            return base.SavedChangesAsync(eventData, result, cancellationToken);
        }
    }
}
