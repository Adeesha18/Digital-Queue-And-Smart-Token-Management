namespace DigitalQueue.Controllers;

public record WorkingDayItem([Range(0, CalendarRules.LastWeekday)] byte Day, bool IsOpen, TimeOnly Opens, TimeOnly Closes);
public record HolidayItem([Required, StringLength(Limits.HolidayNameLength)] string Name, DateOnly Date);
public record OrganizationSettings([Required, StringLength(Limits.NameLength)] string Name, [Required] string Category,
    [StringLength(Limits.DescriptionLength)] string? Description, [StringLength(Limits.DescriptionLength)] string? Address,
    [Phone, StringLength(Limits.PhoneLength)] string? Phone, [EmailAddress, StringLength(Limits.EmailLength)] string? Email,
    [Required] string TimeZoneId, [Range(0, Limits.AdvanceDays)] int AdvanceDays,
    [Range(1, Limits.TokenDigits)] int Padding, [RegularExpression(Patterns.OrganizationPrefix)] string? Prefix, bool Appointments,
    TimeOnly Opens, TimeOnly Closes,
    [Required, MinLength(CalendarRules.DaysPerWeek), MaxLength(CalendarRules.DaysPerWeek)] List<WorkingDayItem> WorkingDays,
    [Required, MaxLength(Limits.Holidays)] List<HolidayItem> Holidays,
    [Required] byte[] Version);

[ApiController, Route(ApiRoutes.Organization), Authorize(Roles = nameof(UserRole.Admin))]
public sealed class OrganizationController(RequestScope scope, TimeZoneInfo zone, SettingsStore store) : ControllerBase
{


    [HttpGet, AllowAnonymous]
    public IActionResult PublicInfo() => Ok(new { scope.Organization.Name, Category = Defaults.Hospital,
        scope.Organization.Description, scope.Organization.Phone, scope.Organization.Email, scope.Organization.Address });

    [HttpGet(ApiRoutes.OrganizationSettings)]
    public IActionResult Settings()
    {
        var currentZone = scope.Organization.TimeZoneId ?? zone.Id;
        var timeZones = Defaults.DefaultTimeZones.Contains(currentZone)
            ? Defaults.DefaultTimeZones
            : [currentZone, .. Defaults.DefaultTimeZones];
        return Ok(new { Settings = Snapshot(), TimeZones = timeZones });
    }

    private OrganizationSettings Snapshot()
    {
        var p = scope.Organization;
        var workingDays = Enumerable.Range(0, CalendarRules.DaysPerWeek).Select(d =>
        {
            var row = p.WorkingDays.SingleOrDefault(w => w.DayOfWeek == (byte)d);
            return new WorkingDayItem((byte)d, row?.IsOpen ?? false, row?.Opens ?? p.Opens, row?.Closes ?? p.Closes);
        }).ToList();
        var holidays = p.Holidays.OrderBy(h => h.Date).Select(h => new HolidayItem(h.Name, h.Date)).ToList();
        return new(p.Name, Defaults.Hospital, p.Description, p.Address, p.Phone, p.Email, p.TimeZoneId ?? zone.Id,
            p.AdvanceDays, p.Padding, p.Prefix, p.Appointments, p.Opens, p.Closes, workingDays, holidays, p.Version);
    }

    [HttpPut(ApiRoutes.OrganizationSettings)]
    public async Task<OrganizationSettings> Update(OrganizationSettings input, CancellationToken ct)
    {
        var p = scope.Organization;
        var before = Snapshot();
        SettingsStore.CheckVersion(p.Version, input.Version);
        Require(input.Category == Defaults.Hospital && TimeZoneInfo.TryFindSystemTimeZoneById(input.TimeZoneId, out _),
            Messages.InvalidOrganization, StatusCodes.Status400BadRequest);
        Window.Validate(input.Opens, input.Closes, []);

        Require(input.WorkingDays.All(w => w != null), Messages.InvalidWeek, StatusCodes.Status400BadRequest);
        Require(input.Holidays.All(h => h != null), Messages.HolidayNameRequired, StatusCodes.Status400BadRequest);
        var daySet = input.WorkingDays.Select(w => w.Day).ToHashSet();
        Require(daySet.Count == CalendarRules.DaysPerWeek && input.WorkingDays.All(w => w.Day <= CalendarRules.LastWeekday),
            Messages.InvalidWeek, StatusCodes.Status400BadRequest);
        Require(input.WorkingDays.Any(w => w.IsOpen),
            Messages.RequiredOpenDay, StatusCodes.Status400BadRequest);
        foreach (var day in input.WorkingDays)
            Window.Validate(day.Opens, day.Closes, []);

        var normalizedHolidays = new List<(string Name, DateOnly Date)>();
        var holidayDates = new HashSet<DateOnly>();
        foreach (var h in input.Holidays)
        {
            var name = h.Name?.Trim() ?? "";
            Require(name.Length is >= 1 and <= Limits.HolidayNameLength, Messages.HolidayNameRequired, StatusCodes.Status400BadRequest);
            Require(holidayDates.Add(h.Date), string.Format(Messages.DuplicateHoliday, h.Date), StatusCodes.Status400BadRequest);
            normalizedHolidays.Add((name, h.Date));
        }

        var proposedDays = input.WorkingDays.Select(w => (w.Day, w.IsOpen, w.Opens, w.Closes)).ToList();
        await store.ProtectOrganizationChange(proposedDays, normalizedHolidays, before.TimeZoneId != input.TimeZoneId, ct);

        p.Name = input.Name.Trim();
        p.Category = Defaults.Hospital;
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

        store.Touch(p);
        await store.Audit(AuditLabels.Organization, before, Snapshot(), ct);
        return Snapshot();
    }
}

