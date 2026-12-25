namespace DigitalQueue.Services;

public sealed class ServiceManagementService(IServiceRepository services, RequestScope scope) : IServiceManagementService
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
        service.IsActive = request.IsActive!.Value;
        await services.Save(service, ct);
        return Info(service);
    }

    public async Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct)
    {
        scope.ValidateDate(date);
        var item = Found(await services.Find(serviceId, ct));
        var open = item.IsActive && item.Schedule.Any(s => s.IsOpen && s.DayOfWeek == (int)date.DayOfWeek);
        return new(date, open ? Math.Max(0, item.DailyTokenLimit - await services.Used(serviceId, date, ct)) : 0, open);
    }

    private static ServiceInfo Info(Service s) => new(s.ServiceId, s.Name, s.DailyTokenLimit, s.IsActive, s.Schedule.Where(x => x.IsOpen).Select(x => (int)x.DayOfWeek).Order().ToArray())
    {
        ServiceProviderId = s.ServiceProviderId,
        Code = s.Code,
        EstimatedDurationMinutes = s.EstimatedDurationMinutes
    };
    private async Task<ServiceInfo> Configure(Service item, ServiceRequest request, CancellationToken ct)
    {
        var days = request.OpenDays.ToHashSet();
        Require(days.All(d => d is >= 0 and <= 6) && days.Count == request.OpenDays.Length, "Use distinct weekdays (Sunday 0 through Saturday 6).", 400);
        if (item.ServiceId != 0)
        {
            var demand = await services.Demand(item.ServiceId, scope.Today, ct);
            Require(demand.All(p => p.Value <= request.DailyTokenLimit && days.Contains((int)p.Key.DayOfWeek)), "Schedule or limit conflicts with issued tokens.");
        }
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
        }
        await services.Save(item, ct);
        return Info(item);
    }
}
