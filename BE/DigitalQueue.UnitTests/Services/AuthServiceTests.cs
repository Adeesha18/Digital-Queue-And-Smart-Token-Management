using DigitalQueue.Common.Enums;
using DigitalQueue.Common.Models;
using DigitalQueue.Data;
using DigitalQueue.Data.Entities;
using DigitalQueue.Data.Repositories;
using DigitalQueue.Services;
using DigitalQueue.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DigitalQueue.UnitTests.Services;

public class AuthServiceTests
{
    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Staff)]
    [InlineData(UserRole.Customer)]
    public async Task Login_ReturnsSignedInUsersProfile(UserRole role)
    {
        var options = new DbContextOptionsBuilder<DigitalQueueDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new DigitalQueueDbContext(options);
        var user = new User
        {
            Name = "Alex Smith",
            Email = "ALEX@EXAMPLE.ORG",
            IsActive = true,
            Role = role
        };
        var hasher = new PasswordHasher<User>();
        const string password = "Example-password-123";
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new AuthService(new UserRepository(db), hasher, new TestTokenIssuer());
        var request = new LoginRequest("alex@example.org", password);
        var response = await service.Login(request, CancellationToken.None);

        Assert.Equal(user.Name, response.Name);
        Assert.Equal(user.Email, response.Email);
        Assert.Equal(role, response.Role);
        Assert.Equal("test-token", response.AccessToken);
    }

    private sealed class TestTokenIssuer : IAccessTokenIssuer
    {
        public string Issue(User user)
        {
            return "test-token";
        }
    }
}
