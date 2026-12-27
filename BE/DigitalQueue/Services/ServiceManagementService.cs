namespace DigitalQueue.Services;

public sealed class ServiceManagementService(IServiceRepository services, RequestScope scope, ServiceCalendar calendar, SettingsStore store) : IServiceManagementService
{
    public async Task<ServiceInfo[]> List(CancellationToken ct)
    {
        return (await services.List(scope.Customer, scope.Staff, ct)).Select(Info).ToArray();
    }

    public Task<ServiceInfo> Create(ServiceRequest request, CancellationToken ct)
    {
        return Configure(new Service { IsActive = true, CreatedAtUtc = DateTime.UtcNow }, request, ct);
    }

    public async Task<ServiceInfo> Update(long serviceId, ServiceRequest request, CancellationToken ct)
    {
        return await Configure(Found(await services.Find(serviceId, ct)), request, ct);
    }

    public async Task<ServiceInfo> Status(long serviceId, StatusRequest request, CancellationToken ct)
    {
        var service = Found(await services.Find(serviceId, ct));
        Require(request.IsActive == true || !await services.Outstanding(serviceId, scope.Today, ct), "Outstanding bookings prevent deactivation.");
        var before = Info(service);
        service.IsActive = request.IsActive!.Value;
        await services.Save(service, ct);
        await store.Audit($"Service:{serviceId}", before, Info(service), ct);
        return Info(service);
    }

    public async Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct)
    {
        scope.ValidateDate(date);
        var item = Found(await services.Find(serviceId, ct));
        var holiday = calendar.Holiday(date);
        var closure = calendar.ClosureReason(item, date);
        if (closure != null)
            return new(date, 0, false, holiday?.Name, closure);

        var earliest = date == scope.Today ? Window.Minute(scope.Now) : 0;
        var hasTime = calendar.Windows(item, date)
            .Any(w => w.End - Math.Max(w.Start, earliest) >= calendar.Duration(item));
        if (!hasTime)
            return new(date, 0, false, null, "Not enough working time left today.");

        var remaining = Math.Max(0, item.DailyTokenLimit - await services.Used(serviceId, date, ct));
        return new(date, remaining, true, null, remaining == 0 ? "Daily token limit reached for this date." : null);
    }

    private ServiceInfo Info(Service s)
    {
        var effectiveDays = s.InheritOrganizationHours
            ? Enumerable.Range(0, 7).Select(d => (byte)d).Where(d => calendar.OrgDay(d).IsOpen).ToArray()
            : s.Schedule.Where(x => x.IsOpen).Select(x => x.DayOfWeek).Order().ToArray();
        var schedule = effectiveDays.Select(day =>
        {
            var eff = calendar.ServiceDay(s, day);
            var row = s.Schedule.SingleOrDefault(x => x.DayOfWeek == day);
            var opens = s.InheritOrganizationHours ? eff.Opens : (row?.Opens ?? eff.Opens);
            var closes = s.InheritOrganizationHours ? eff.Closes : (row?.Closes ?? eff.Closes);
            return new Hours(day, opens, closes, [.. (row?.Breaks ?? [])]);
        }).ToArray();
        return new(s.ServiceId, s.Name, s.DailyTokenLimit, s.IsActive,
            effectiveDays.Select(d => (int)d).ToArray(), s.ServiceProviderId,
            s.Code, s.EstimatedDurationMinutes, s.Prefix, s.Appointments, s.Description,
            schedule, s.Version, s.InheritOrganizationHours);
    }

    private async Task<ServiceInfo> Configure(Service item, ServiceRequest request, CancellationToken ct)
    {
        HashSet<int> days;
        Hours[] normalized;
        if (request.InheritOrganizationHours)
        {
            var orgOpenDays = Enumerable.Range(0, 7).Select(d => (byte)d)
                .Where(d => calendar.OrgDay(d).IsOpen).ToArray();
            Require(orgOpenDays.Length > 0, "Configure organization working days before creating a service.", 400);
            var breaksByDay = (request.Schedule ?? []).Where(x => x != null)
                .GroupBy(x => x.Day).ToDictionary(g => g.Key, g => g.First().Breaks);
            days = orgOpenDays.Select(d => (int)d).ToHashSet();
            normalized = orgOpenDays.Select(day =>
            {
                var orgDay = calendar.OrgDay(day);
                var breaks = breaksByDay.TryGetValue(day, out var b) ? b : [];
                return new Hours(day, orgDay.Opens, orgDay.Closes, breaks);
            }).ToArray();
        }
        else
        {
            days = request.OpenDays.ToHashSet();
            Require(days.Count > 0, "Select at least one working day.", 400);
            Require(days.All(d => d is >= 0 and <= 6) && days.Count == request.OpenDays.Length,
                "Use distinct weekdays (Sunday 0 through Saturday 6).", 400);
            Require(request.Schedule.All(x => x != null) && days.Count == request.Schedule.Length &&
                days.SetEquals(request.Schedule.Select(x => x.Day)), "Supply hours for every open day.", 400);
            normalized = request.Schedule;
        }

        foreach (var hours in normalized)
        {
            var orgDay = calendar.OrgDay((byte)hours.Day);
            Require(orgDay.IsOpen,
                $"Service cannot be open on {(DayOfWeek)hours.Day} because the organization is closed.", 400);
            Require(hours.Opens >= orgDay.Opens && hours.Closes <= orgDay.Closes,
                $"Service hours on {(DayOfWeek)hours.Day} must be within organization hours ({orgDay.Opens:HH\\:mm}–{orgDay.Closes:HH\\:mm}).", 400);
            Window.Validate(hours.Opens, hours.Closes, hours.Breaks);
            Require(Window.Split(hours.Opens, hours.Closes, hours.Breaks).Any(w => w.Length >= request.EstimatedDurationMinutes),
                $"Each open day needs room for one full {request.EstimatedDurationMinutes}-minute service.", 400);
        }

        var before = Info(item);
        if (item.ServiceId != 0)
        {
            SettingsStore.CheckVersion(item.Version, request.Version);
            store.Touch(item);
            var demand = await services.Demand(item.ServiceId, scope.Today, ct);
            Require(demand.All(p => p.Value <= request.DailyTokenLimit && days.Contains((int)p.Key.DayOfWeek)),
                "Schedule or limit conflicts with issued tokens.");
        }
        item.ServiceProviderId ??= scope.Organization.ServiceProviderId;
        item.Prefix = request.Prefix.ToUpperInvariant();
        if (before.Prefix != item.Prefix)
            await store.CheckPrefix(item, ct);
        item.Description = request.Description;
        item.EstimatedDurationMinutes = request.EstimatedDurationMinutes;
        item.InheritOrganizationHours = request.InheritOrganizationHours;
        item.Appointments = request.Appointments;
        item.Name = request.Name.Trim();
        item.DailyTokenLimit = request.DailyTokenLimit;
        for (byte day = 0; day < 7; day++)
        {
            var row = item.Schedule.SingleOrDefault(s => s.DayOfWeek == day);
            if (row == null)
            {
                row = new ServiceSchedule { DayOfWeek = day };
                item.Schedule.Add(row);
            }
            row.IsOpen = days.Contains(day);
            if (!row.IsOpen)
            {
                row.Breaks = [];
                continue;
            }
            var hours = normalized.Single(x => x.Day == day);
            row.Opens = hours.Opens;
            row.Closes = hours.Closes;
            row.Breaks = hours.Breaks;
        }
        if (item.ServiceId != 0) await store.ProtectAppointments(item, ct);
        await services.Save(item, ct);
        await store.Audit($"Service:{item.ServiceId}", before, Info(item), ct);
        return Info(item);
    }
}
