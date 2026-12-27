namespace DigitalQueue.Controllers;

public record OrganizationSettings([Required, StringLength(150)] string Name, [Required] string Category,
    [StringLength(500)] string? Description, [StringLength(500)] string? Address,
    [Phone, StringLength(32)] string? Phone, [EmailAddress, StringLength(254)] string? Email,
    [Required] string TimeZoneId, [Range(0, 365)] int AdvanceDays, [Range(1, 1440)] int DefaultMinutes,
    [Range(1, 8)] int Padding, [RegularExpression("[A-Za-z]{0,8}")] string? Prefix, bool Appointments,
    TimeOnly Opens, TimeOnly Closes, [Required, MaxLength(366)] List<DateOnly> Holidays, [Required] byte[] Version);

[ApiController, Route("api/organization"), Authorize(Roles = "Admin")]
public sealed class OrganizationController(RequestScope scope, TimeZoneInfo zone, SettingsStore store) : ControllerBase
{
    private static readonly string[] Categories = ["Hospital", "Bank", "Government Office", "Service Center",
        "Customer Support Center", "Educational Institution", "Other"];

    [HttpGet, AllowAnonymous]
    public IActionResult PublicInfo() => Ok(new { scope.Organization.Name, scope.Organization.Category,
        scope.Organization.Description, scope.Organization.Phone, scope.Organization.Email, scope.Organization.Address });

    [HttpGet("settings")]
    public IActionResult Settings() => Ok(new { Settings = Snapshot(), Categories });

    private OrganizationSettings Snapshot()
    {
        var p = scope.Organization;
        return new(p.Name, p.Category, p.Description, p.Address, p.Phone, p.Email, p.TimeZoneId ?? zone.Id,
            p.AdvanceDays, p.DefaultMinutes, p.Padding, p.Prefix, p.Appointments, p.Opens, p.Closes, p.Holidays, p.Version);
    }

    [HttpPut("settings")]
    public async Task<OrganizationSettings> Update(OrganizationSettings input, CancellationToken ct)
    {
        var p = scope.Organization;
        var before = Snapshot();
        SettingsStore.CheckVersion(p.Version, input.Version);
        Require(Categories.Contains(input.Category) && TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZoneId, out _),
            "Choose a valid organization type and time zone.", 400);
        Window.Validate(input.Opens, input.Closes, []);
        Require((input.Closes - input.Opens).TotalMinutes >= input.DefaultMinutes, "Default duration exceeds hours.", 400);
        await store.ProtectDates(input.Holidays, before.TimeZoneId != input.TimeZoneId, ct);
        p.Name = input.Name.Trim();
        p.Category = input.Category;
        p.Description = input.Description ?? "";
        p.Address = input.Address;
        p.Phone = input.Phone;
        p.Email = input.Email;
        p.TimeZoneId = input.TimeZoneId;
        p.AdvanceDays = input.AdvanceDays;
        p.DefaultMinutes = input.DefaultMinutes;
        p.Padding = input.Padding;
        p.Prefix = input.Prefix?.ToUpperInvariant() ?? "";
        p.Appointments = input.Appointments;
        p.Opens = input.Opens;
        p.Closes = input.Closes;
        p.Holidays = input.Holidays.Distinct().Order().ToList();
        await store.Audit("Organization", before, Snapshot(), ct);
        return Snapshot();
    }
}
