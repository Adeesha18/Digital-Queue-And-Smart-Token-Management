namespace DigitalQueue.Services;

public sealed class OrganizationService(
    RequestScope scope,
    TimeZoneInfo zone,
    ISettingsRepository settingsRepository,
    SettingsStore store) : IOrganizationService
{
    public OrganizationInfo PublicInfo()
    {
        var organization = scope.Organization;
        return new OrganizationInfo
        {
            Name = organization.Name,
            Category = Defaults.Hospital,
            Description = organization.Description,
            Phone = organization.Phone,
            Email = organization.Email,
            Address = organization.Address
        };
    }

    public OrganizationSettingsResponse Settings()
    {
        var currentZone = scope.Organization.TimeZoneId ?? zone.Id;
        var timeZones = Defaults.DefaultTimeZones.Contains(currentZone)
            ? Defaults.DefaultTimeZones
            : [currentZone, .. Defaults.DefaultTimeZones];
        return new OrganizationSettingsResponse(Snapshot(), timeZones);
    }

    public async Task<OrganizationSettings> Update(
        OrganizationSettings input,
        CancellationToken cancellationToken)
    {
        var organization = scope.Organization;
        var before = Snapshot();
        SettingsStore.CheckVersion(organization.Version, input.Version);
        ValidateSettings(input);
        input = input with { Holidays = NormalizeHolidays(input.Holidays) };
        var timeZoneChanged = before.TimeZoneId != input.TimeZoneId;
        await store.ProtectOrganizationChange(input, timeZoneChanged, cancellationToken);

        ApplySettings(input);
        UpdateWorkingDays(input.WorkingDays);
        UpdateHolidays(input.Holidays);
        settingsRepository.Touch(organization);

        // Saving the audit also refreshes the organization row version.
        await store.Audit(new SettingsAudit(AuditLabels.Organization, before, Snapshot()), cancellationToken);
        return Snapshot();
    }

    private static void ValidateSettings(OrganizationSettings input)
    {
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
        {
            Window.Validate(day.Opens, day.Closes, []);
        }
    }

    private static List<HolidayItem> NormalizeHolidays(List<HolidayItem> holidays)
    {
        var normalizedHolidays = new List<HolidayItem>();
        var holidayDates = new HashSet<DateOnly>();
        foreach (var holiday in holidays)
        {
            var name = holiday.Name?.Trim() ?? "";
            Require(name.Length is >= 1 and <= Limits.HolidayNameLength, Messages.HolidayNameRequired, StatusCodes.Status400BadRequest);
            Require(holidayDates.Add(holiday.Date), string.Format(Messages.DuplicateHoliday, holiday.Date), StatusCodes.Status400BadRequest);
            normalizedHolidays.Add(holiday with { Name = name });
        }

        return normalizedHolidays;
    }

    private void ApplySettings(OrganizationSettings input)
    {
        var organization = scope.Organization;
        organization.Name = input.Name.Trim();
        organization.Category = Defaults.Hospital;
        organization.Description = input.Description ?? "";
        organization.Address = input.Address;
        organization.Phone = input.Phone;
        organization.Email = input.Email;
        organization.TimeZoneId = input.TimeZoneId;
        organization.AdvanceDays = input.AdvanceDays;
        organization.Padding = input.Padding;
        organization.Prefix = input.Prefix?.ToUpperInvariant() ?? "";
        organization.Appointments = input.Appointments;
        organization.Opens = input.Opens;
        organization.Closes = input.Closes;
    }

    private void UpdateWorkingDays(List<WorkingDayItem> workingDays)
    {
        var organization = scope.Organization;
        foreach (var day in workingDays)
        {
            var existing = organization.WorkingDays.SingleOrDefault(w => w.DayOfWeek == day.Day);
            if (existing == null)
            {
                existing = new OrganizationWorkingDay { DayOfWeek = day.Day };
                organization.WorkingDays.Add(existing);
            }

            existing.IsOpen = day.IsOpen;
            existing.Opens = day.Opens;
            existing.Closes = day.Closes;
        }
    }

    private void UpdateHolidays(List<HolidayItem> normalizedHolidays)
    {
        var organization = scope.Organization;
        var incomingByDate = normalizedHolidays.ToDictionary(holiday => holiday.Date, holiday => holiday.Name);
        organization.Holidays.RemoveAll(holiday => !incomingByDate.ContainsKey(holiday.Date));
        foreach (var holiday in organization.Holidays)
        {
            holiday.Name = incomingByDate[holiday.Date];
        }

        var existingDates = organization.Holidays.Select(holiday => holiday.Date).ToHashSet();
        foreach (var (name, date) in normalizedHolidays)
        {
            if (!existingDates.Contains(date))
            {
                organization.Holidays.Add(new OrganizationHoliday { Name = name, Date = date });
            }
        }
    }

    private OrganizationSettings Snapshot()
    {
        var organization = scope.Organization;
        var workingDays = Enumerable.Range(0, CalendarRules.DaysPerWeek)
            .Select(day =>
            {
                var schedule = organization.WorkingDays.SingleOrDefault(row => row.DayOfWeek == day);
                return new WorkingDayItem
                {
                    Day = (byte)day,
                    IsOpen = schedule?.IsOpen ?? false,
                    Opens = schedule?.Opens ?? organization.Opens,
                    Closes = schedule?.Closes ?? organization.Closes
                };
            })
            .ToList();

        var holidays = organization.Holidays
            .OrderBy(holiday => holiday.Date)
            .Select(holiday => new HolidayItem(holiday.Name, holiday.Date))
            .ToList();

        return new OrganizationSettings
        {
            Name = organization.Name,
            Category = Defaults.Hospital,
            Description = organization.Description,
            Address = organization.Address,
            Phone = organization.Phone,
            Email = organization.Email,
            TimeZoneId = organization.TimeZoneId ?? zone.Id,
            AdvanceDays = organization.AdvanceDays,
            Padding = organization.Padding,
            Prefix = organization.Prefix,
            Appointments = organization.Appointments,
            Opens = organization.Opens,
            Closes = organization.Closes,
            WorkingDays = workingDays,
            Holidays = holidays,
            Version = organization.Version
        };
    }
}
