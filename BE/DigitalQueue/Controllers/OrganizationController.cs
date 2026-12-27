namespace DigitalQueue.Controllers;

public record WorkingDayItem([Range(0, 6)] byte Day, bool IsOpen, TimeOnly Opens, TimeOnly Closes);
public record HolidayItem([Required, StringLength(100)] string Name, DateOnly Date);
public record OrganizationSettings([Required, StringLength(150)] string Name, [Required] string Category,
    [StringLength(500)] string? Description, [StringLength(500)] string? Address,
    [Phone, StringLength(32)] string? Phone, [EmailAddress, StringLength(254)] string? Email,
    [Required] string TimeZoneId, [Range(0, 365)] int AdvanceDays,
    [Range(1, 8)] int Padding, [RegularExpression("[A-Za-z]{0,8}")] string? Prefix, bool Appointments,
    TimeOnly Opens, TimeOnly Closes,
    [Required, MinLength(7), MaxLength(7)] List<WorkingDayItem> WorkingDays,
    [Required, MaxLength(366)] List<HolidayItem> Holidays,
    [Required] byte[] Version);

[ApiController, Route("api/organization"), Authorize(Roles = "Admin")]
public sealed class OrganizationController(RequestScope scope, TimeZoneInfo zone, SettingsStore store) : ControllerBase
{
    private static readonly string[] Categories = ["Hospital", "Bank", "Government Office", "Service Center",
        "Customer Support Center", "Educational Institution", "Other"];

    private static readonly string[] DefaultTimeZones =
    [
        "Asia/Kolkata", "UTC", "Asia/Dubai", "Asia/Singapore", "Asia/Tokyo",
        "Europe/London", "Europe/Berlin", "America/New_York", "America/Chicago",
        "America/Denver", "America/Los_Angeles", "Australia/Sydney"
    ];

    [HttpGet, AllowAnonymous]
    public IActionResult PublicInfo() => Ok(new { scope.Organization.Name, scope.Organization.Category,
        scope.Organization.Description, scope.Organization.Phone, scope.Organization.Email, scope.Organization.Address });

    [HttpGet("settings")]
    public IActionResult Settings()
    {
        var currentZone = scope.Organization.TimeZoneId ?? zone.Id;
        var timeZones = DefaultTimeZones.Contains(currentZone)
            ? DefaultTimeZones
            : [currentZone, .. DefaultTimeZones];
        return Ok(new { Settings = Snapshot(), Categories, TimeZones = timeZones });
    }

    private OrganizationSettings Snapshot()
    {
        var p = scope.Organization;
        var workingDays = Enumerable.Range(0, 7).Select(d =>
        {
            var row = p.WorkingDays.SingleOrDefault(w => w.DayOfWeek == (byte)d);
            return new WorkingDayItem((byte)d, row?.IsOpen ?? false, row?.Opens ?? p.Opens, row?.Closes ?? p.Closes);
        }).ToList();
        var holidays = p.Holidays.OrderBy(h => h.Date).Select(h => new HolidayItem(h.Name, h.Date)).ToList();
        return new(p.Name, p.Category, p.Description, p.Address, p.Phone, p.Email, p.TimeZoneId ?? zone.Id,
            p.AdvanceDays, p.Padding, p.Prefix, p.Appointments, p.Opens, p.Closes, workingDays, holidays, p.Version);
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

        var daySet = input.WorkingDays.Select(w => w.Day).ToHashSet();
        Require(daySet.Count == 7 && input.WorkingDays.All(w => w.Day <= 6),
            "Supply distinct entries for all seven weekdays (Sunday 0 through Saturday 6).", 400);
        Require(input.WorkingDays.Any(w => w.IsOpen),
            "Select at least one open working day.", 400);
        foreach (var day in input.WorkingDays)
            Window.Validate(day.Opens, day.Closes, []);

        var normalizedHolidays = new List<(string Name, DateOnly Date)>();
        var holidayDates = new HashSet<DateOnly>();
        foreach (var h in input.Holidays)
        {
            var name = h.Name?.Trim() ?? "";
            Require(name.Length is >= 1 and <= 100, "Enter a name for every holiday (up to 100 characters).", 400);
            Require(holidayDates.Add(h.Date), $"Duplicate holiday date: {h.Date:yyyy-MM-dd}.", 400);
            normalizedHolidays.Add((name, h.Date));
        }

        var proposedDays = input.WorkingDays.Select(w => (w.Day, w.IsOpen, w.Opens, w.Closes)).ToList();
        await store.ProtectOrganizationChange(proposedDays, normalizedHolidays, before.TimeZoneId != input.TimeZoneId, ct);

        p.Name = input.Name.Trim();
        p.Category = input.Category;
        p.Description = input.Description ?? "";
        p.Address = input.Address;
        p.Phone = input.Phone;
        p.Email = input.Email;
        p.TimeZoneId = input.TimeZoneId;
        p.AdvanceDays = input.AdvanceDays;
        p.Padding = input.Padding;
        p.Prefix = input.Prefix?.ToUpperInvariant() ?? "";
        p.Appointments = input.Appointments;
        p.Opens = input.Opens;
        p.Closes = input.Closes;

        foreach (var day in input.WorkingDays)
        {
            var existing = p.WorkingDays.SingleOrDefault(w => w.DayOfWeek == day.Day);
            if (existing == null)
                p.WorkingDays.Add(new OrganizationWorkingDay
                {
                    DayOfWeek = day.Day,
                    IsOpen = day.IsOpen,
                    Opens = day.Opens,
                    Closes = day.Closes
                });
            else
            {
                existing.IsOpen = day.IsOpen;
                existing.Opens = day.Opens;
                existing.Closes = day.Closes;
            }
        }

        var incomingByDate = normalizedHolidays.ToDictionary(h => h.Date, h => h.Name);
        p.Holidays.RemoveAll(h => !incomingByDate.ContainsKey(h.Date));
        foreach (var h in p.Holidays)
            h.Name = incomingByDate[h.Date];
        var existingDates = p.Holidays.Select(h => h.Date).ToHashSet();
        foreach (var (name, date) in normalizedHolidays)
            if (!existingDates.Contains(date))
                p.Holidays.Add(new OrganizationHoliday { Name = name, Date = date });

        await store.Audit("Organization", before, Snapshot(), ct);
        return Snapshot();
    }
}

