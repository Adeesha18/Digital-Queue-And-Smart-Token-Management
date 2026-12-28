using System.Text.Json;
using DigitalQueue.Controllers;
using DigitalQueue.Common.Models;
using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

namespace DigitalQueue.UnitTests.Controllers;

public class OrganizationControllerTests
{
    private readonly RequestScope scope = new(null!, TimeZoneInfo.Utc, null!, null!);
    private readonly OrganizationController controller;
    private readonly OrganizationSettings settings;

    public OrganizationControllerTests()
    {
        scope.Initialize(new ServiceProvider
        {
            Name = "Clinic",
            Address = "Main Street",
            Description = "Outpatient care",
            Opens = new(9, 0),
            Closes = new(17, 0),
            Version = [1, 2],
            WorkingDays = [new() { DayOfWeek = 1, IsOpen = true, Opens = new(10, 0), Closes = new(16, 0) }]
        });

        var service = new OrganizationService(scope, TimeZoneInfo.Utc, null!, null!);
        controller = new OrganizationController(service);
        settings = controller.Settings().Value!.Settings;
    }

    [Fact]
    public void Settings_MapsOrganizationFieldsByName()
    {
        Assert.Equal("Main Street", settings.Address);
        Assert.Equal("Outpatient care", settings.Description);
    }

    [Fact]
    public void Settings_DefaultsMissingWeekdaysToClosed()
    {
        Assert.Equal(7, settings.WorkingDays.Count);
        Assert.Equal(new TimeOnly(10, 0), settings.WorkingDays[1].Opens);
        Assert.False(settings.WorkingDays[0].IsOpen);
    }

    [Fact]
    public void Settings_PreservesVersionAndTimeZoneThroughJson()
    {
        var json = JsonSerializer.Serialize(settings, JsonSerializerOptions.Web);
        var input = JsonSerializer.Deserialize<OrganizationSettings>(json, JsonSerializerOptions.Web);
        Assert.NotNull(input);
        Assert.Equal(settings.Version, input.Version);
        Assert.Equal("UTC", input.TimeZoneId);
    }

    [Fact]
    public async Task Update_RejectsStaleVersionBeforeMutation()
    {
        var input = settings with { Name = "Changed", Version = [0] };
        var error = await Assert.ThrowsAsync<RequestFailure>(() => controller.Update(input, CancellationToken.None));
        Assert.Equal(409, error.Status);
        Assert.Equal("Clinic", scope.Organization.Name);
    }

    [Fact]
    public async Task Update_RejectsEmptyWorkingWeek()
    {
        var input = settings with { WorkingDays = [] };
        var error = await Assert.ThrowsAsync<RequestFailure>(() => controller.Update(input, CancellationToken.None));
        Assert.Equal(400, error.Status);
    }
}
