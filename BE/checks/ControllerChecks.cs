#:property PublishAot=false
#:project ../DigitalQueue/DigitalQueue.csproj

using System.Text.Json;
using DigitalQueue.Common.Models;
using DigitalQueue.Controllers;
using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    Console.WriteLine($"PASS {description}");
}

var scope = new RequestScope(null!, TimeZoneInfo.Utc, null!, null!);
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
var controller = new OrganizationController(service);
var settings = controller.Settings().Value!.Settings;
Check(settings.Address == "Main Street" && settings.Description == "Outpatient care", "Organization fields map by name");
Check(settings.WorkingDays.Count == 7 && settings.WorkingDays[1].Opens == new TimeOnly(10, 0)
    && !settings.WorkingDays[0].IsOpen, "Missing weekdays default to closed");
var json = JsonSerializer.Serialize(settings, JsonSerializerOptions.Web);
var input = JsonSerializer.Deserialize<OrganizationSettings>(json, JsonSerializerOptions.Web)!;
Check(input.Version.SequenceEqual(settings.Version) && input.TimeZoneId == "UTC", "Settings JSON round trip");

try
{
    await controller.Update(input with { Name = "Changed", Version = [0] }, CancellationToken.None);
    throw new InvalidOperationException("Stale update accepted");
}
catch (RequestFailure failure)
{
    Check(failure.Status == 409 && scope.Organization.Name == "Clinic", "Stale update rejected before mutation");
}

try
{
    await controller.Update(input with { WorkingDays = [] }, CancellationToken.None);
    throw new InvalidOperationException("Empty week accepted");
}
catch (RequestFailure failure)
{
    Check(failure.Status == 400, "Invalid working week rejected by service");
}
