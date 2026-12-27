using DigitalQueue.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DigitalQueue.Configuration;

internal static class AdminProvisioning
{
    public static async Task<int> ProvisionAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var admin = app.Configuration.GetSection("Admin").Get<AdminSettings>() ?? new AdminSettings();
        if (!Validator.TryValidateObject(admin, new ValidationContext(admin), null, true))
        {
            Console.Error.WriteLine("Supply Admin:Name (up to 150 characters), a valid Admin:Email, and Admin:Password (10-128 characters) in appsettings.json.");
            return 1;
        }
        var request = new RegisterRequest(admin.Name, admin.Email, admin.Password);
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<DigitalQueueDbContext>();
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await scope.ServiceProvider.GetRequiredService<IAuthService>().Create(request, UserRole.Admin, default);
            await tx.CommitAsync();
            Console.WriteLine("Administrator created.");
            return 0;
        }
        catch (RequestFailure failure)
        {
            Console.Error.WriteLine(failure.Message);
            return 1;
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException)
        {
            Console.Error.WriteLine("Provisioning failed. Check SQL Server access, migrations and account uniqueness.");
            return 1;
        }
    }
}
