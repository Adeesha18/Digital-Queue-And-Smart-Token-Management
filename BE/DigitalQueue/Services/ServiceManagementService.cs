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
        var earliest = date == scope.Today ? Window.Minute(scope.Now) : 0;
        var open = item.IsActive && calendar.Windows(item, date)
            .Any(w => w.End - Math.Max(w.Start, earliest) >= calendar.Duration(item));
        return new(date, open ? Math.Max(0, item.DailyTokenLimit - await services.Used(serviceId, date, ct)) : 0, open);
    }

    private static ServiceInfo Info(Service s) => new(s.ServiceId, s.Name, s.DailyTokenLimit, s.IsActive,
        s.Schedule.Where(x => x.IsOpen).Select(x => (int)x.DayOfWeek).Order().ToArray(), s.ServiceProviderId,
        s.Code, s.EstimatedDurationMinutes, s.Prefix, s.Appointments, s.Description,
        s.Schedule.Where(x => x.IsOpen).Select(x => new Hours(x.DayOfWeek, x.Opens, x.Closes, [.. x.Breaks])).ToArray(), s.Version);

    private async Task<ServiceInfo> Configure(Service item, ServiceRequest request, CancellationToken ct)
    {
        var days = request.OpenDays.ToHashSet();
        Require(days.All(d => d is >= 0 and <= 6) && days.Count == request.OpenDays.Length, "Use distinct weekdays (Sunday 0 through Saturday 6).", 400);
        Require(request.Schedule.All(x => x != null) && days.Count == request.Schedule.Length &&
            days.SetEquals(request.Schedule.Select(x => x.Day)), "Supply hours for every open day.", 400);
        foreach (var hours in request.Schedule)
        {
            Window.Validate(hours.Opens, hours.Closes, hours.Breaks);
            Require(Window.Split(hours.Opens, hours.Closes, hours.Breaks).Any(w => w.Length >= request.EstimatedDurationMinutes),
                "Each open day needs room for one full service.", 400);
        }
        var before = Info(item);
        if (item.ServiceId != 0)
        {
            SettingsStore.CheckVersion(item.Version, request.Version);
            store.Touch(item);
            var demand = await services.Demand(item.ServiceId, scope.Today, ct);
            Require(demand.All(p => p.Value <= request.DailyTokenLimit && days.Contains((int)p.Key.DayOfWeek)), "Schedule or limit conflicts with issued tokens.");
        }
        item.ServiceProviderId ??= scope.Organization.ServiceProviderId;
        item.Prefix = request.Prefix.ToUpperInvariant();
        if (before.Prefix != item.Prefix)
            await store.CheckPrefix(item, ct);
        item.Description = request.Description;
        item.EstimatedDurationMinutes = request.EstimatedDurationMinutes;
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
            if (!row.IsOpen) continue;
            var hours = request.Schedule.Single(x => x.Day == day);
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
