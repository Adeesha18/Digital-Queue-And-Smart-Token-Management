namespace DigitalQueue.Services;

public sealed class ServiceManagementService(
    IServiceRepository services,
    RequestScope scope,
    ServiceCalendar calendar,
    ISettingsRepository settingsRepository,
    SettingsStore store) : IServiceManagementService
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
        Require(request.IsActive == true || !await services.Outstanding(serviceId, scope.Today, ct), Messages.OutstandingBookings);
        var before = Info(service);
        service.IsActive = request.IsActive!.Value;
        await services.Save(service, ct);
        await store.Audit(new SettingsAudit(string.Format(AuditLabels.Service, serviceId), before, Info(service)), ct);
        return Info(service);
    }

    public async Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct)
    {
        scope.ValidateDate(date);
        var item = Found(await services.Find(serviceId, ct));
        var holiday = calendar.Holiday(date);
        var closure = calendar.ClosureReason(item, date);
        if (closure != null)
            return new Availability
            {
                Date = date,
                Remaining = 0,
                IsOpen = false,
                HolidayName = holiday?.Name,
                Reason = closure
            };

        var earliest = date == scope.Today ? Window.Minute(scope.Now) : 0;
        var hasTime = calendar.Windows(item, date)
            .Any(w => w.End - Math.Max(w.Start, earliest) >= calendar.Duration(item));
        if (!hasTime)
            return new Availability
            {
                Date = date,
                Remaining = 0,
                IsOpen = false,
                HolidayName = null,
                Reason = Messages.InsufficientTime
            };

        var remaining = Math.Max(0, item.DailyTokenLimit - await services.Used(serviceId, date, ct));
        return new Availability
        {
            Date = date,
            Remaining = remaining,
            IsOpen = true,
            HolidayName = null,
            Reason = remaining == 0 ? Messages.CapacityReached : null
        };
    }

    private ServiceInfo Info(Service s)
    {
        var effectiveDays = s.InheritOrganizationHours
            ? Enumerable.Range(0, CalendarRules.DaysPerWeek).Select(d => (byte)d).Where(d => calendar.OrgDay(d).IsOpen).ToArray()
            : s.Schedule.Where(x => x.IsOpen).Select(x => x.DayOfWeek).Order().ToArray();
        var schedule = effectiveDays.Select(day =>
        {
            var eff = calendar.ServiceDay(s, day);
            var row = s.Schedule.SingleOrDefault(x => x.DayOfWeek == day);
            var opens = s.InheritOrganizationHours ? eff.Opens : (row?.Opens ?? eff.Opens);
            var closes = s.InheritOrganizationHours ? eff.Closes : (row?.Closes ?? eff.Closes);
            return new Hours
            {
                Day = day,
                Opens = opens,
                Closes = closes,
                Breaks = [.. (row?.Breaks ?? [])]
            };
        }).ToArray();
        return new ServiceInfo
        {
            ServiceId = s.ServiceId,
            Name = s.Name,
            DailyTokenLimit = s.DailyTokenLimit,
            IsActive = s.IsActive,
            OpenDays = effectiveDays.Select(d => (int)d).ToArray(),
            ServiceProviderId = s.ServiceProviderId,
            Code = s.Code,
            EstimatedDurationMinutes = s.EstimatedDurationMinutes,
            Prefix = s.Prefix,
            Appointments = s.Appointments,
            Description = s.Description,
            Schedule = schedule,
            Version = s.Version,
            InheritOrganizationHours = s.InheritOrganizationHours
        };
    }

    private async Task<ServiceInfo> Configure(Service item, ServiceRequest request, CancellationToken ct)
    {
        HashSet<int> days;
        Hours[] normalized;
        if (request.InheritOrganizationHours)
        {
            var orgOpenDays = Enumerable.Range(0, CalendarRules.DaysPerWeek).Select(d => (byte)d)
                .Where(d => calendar.OrgDay(d).IsOpen).ToArray();
            Require(orgOpenDays.Length > 0, Messages.ConfigureWorkingDays, StatusCodes.Status400BadRequest);
            var breaksByDay = (request.Schedule ?? []).Where(x => x != null)
                .GroupBy(x => x.Day).ToDictionary(g => g.Key, g => g.First().Breaks);
            days = orgOpenDays.Select(d => (int)d).ToHashSet();
            normalized = orgOpenDays.Select(day =>
            {
                var orgDay = calendar.OrgDay(day);
                var breaks = breaksByDay.TryGetValue(day, out var b) ? b : [];
                return new Hours
                {
                    Day = day,
                    Opens = orgDay.Opens,
                    Closes = orgDay.Closes,
                    Breaks = breaks
                };
            }).ToArray();
        }
        else
        {
            days = request.OpenDays.ToHashSet();
            Require(days.Count > 0, Messages.RequiredWorkingDay, StatusCodes.Status400BadRequest);
            Require(days.All(d => d is >= 0 and <= CalendarRules.LastWeekday) && days.Count == request.OpenDays.Length,
                Messages.InvalidWeekdays, StatusCodes.Status400BadRequest);
            Require(request.Schedule.All(x => x != null) && days.Count == request.Schedule.Length &&
                days.SetEquals(request.Schedule.Select(x => x.Day)), Messages.MissingHours, StatusCodes.Status400BadRequest);
            normalized = request.Schedule;
        }

        foreach (var hours in normalized)
        {
            var orgDay = calendar.OrgDay((byte)hours.Day);
            Require(orgDay.IsOpen,
                string.Format(Messages.ClosedOrganizationDay, (DayOfWeek)hours.Day), StatusCodes.Status400BadRequest);
            Require(hours.Opens >= orgDay.Opens && hours.Closes <= orgDay.Closes,
                string.Format(Messages.ServiceOutsideOrganization, (DayOfWeek)hours.Day, orgDay.Opens, orgDay.Closes), StatusCodes.Status400BadRequest);
            Window.Validate(hours.Opens, hours.Closes, hours.Breaks);
            Require(Window.Split(hours.Opens, hours.Closes, hours.Breaks).Any(w => w.Length >= request.EstimatedDurationMinutes),
                string.Format(Messages.DurationConflict, request.EstimatedDurationMinutes), StatusCodes.Status400BadRequest);
        }

        var before = Info(item);
        if (item.ServiceId != 0)
        {
            SettingsStore.CheckVersion(item.Version, request.Version);
            settingsRepository.Touch(item);
            var demand = await services.Demand(item.ServiceId, scope.Today, ct);
            Require(demand.All(p => p.Value <= request.DailyTokenLimit && days.Contains((int)p.Key.DayOfWeek)),
                Messages.ScheduleConflict);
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
        for (byte day = 0; day < CalendarRules.DaysPerWeek; day++)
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
        await store.Audit(new SettingsAudit(string.Format(AuditLabels.Service, item.ServiceId), before, Info(item)), ct);
        return Info(item);
    }
}
