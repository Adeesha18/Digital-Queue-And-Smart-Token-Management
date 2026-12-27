namespace DigitalQueue.Controllers;

[ApiController, Authorize]
public sealed class ServicesController(IServiceManagementService service, ICounterRepository counters, ITokenRepository tokens,
    IQueueRepository queue, IReportRepository reports, RequestScope scope, IServiceRepository catalog, ServiceCalendar calendar) : ControllerBase
{
    [HttpGet(ApiRoutes.Services)]

    public Task<ServiceInfo[]> List(CancellationToken ct) => service.List(ct);

    [HttpGet(ApiRoutes.BookingWindow)]
    public IActionResult BookingWindow()
    {
        var holidays = scope.Organization.Holidays
            .Where(h => h.Date >= scope.Today && h.Date <= scope.LastDate)
            .OrderBy(h => h.Date)
            .Select(h => new { h.Name, h.Date })
            .ToArray();
        return Ok(new { scope.Today, scope.LastDate, Holidays = holidays });
    }

    [HttpGet(ApiRoutes.Performance)]
    [Authorize(Policy = Policies.ManageServices)]
    public async Task<ServicePerformance[]> Performance(CancellationToken ct)
    {
        var items = await catalog.List(false, null, ct);
        var desks = await counters.List(null, null, ct);
        await scope.Activate(null, ct);
        var waiting = await queue.WaitingCounts(scope.Today, ct);
        var result = new List<ServicePerformance>(items.Count);
        foreach (var item in items)
        {
            var samples = (await reports.Recent(item.ServiceId, ct)).Where(m => m > 0).ToArray();
            double? actual = samples.Length >= CalendarRules.MinimumSamplesForActualAverage
                ? Math.Round(samples.Average(), 1)
                : null;
            result.Add(new(
                item.ServiceId,
                item.Name,
                item.IsActive,
                item.EstimatedDurationMinutes,
                actual,
                samples.Length,
                desks.Count(c => c.ServiceId == item.ServiceId && c.IsActive && !c.Offline),
                waiting.GetValueOrDefault(item.ServiceId)));
        }
        return result.ToArray();
    }

    [HttpGet(ApiRoutes.Providers)]
    [Authorize(Policy = Policies.BookTokens)]
    public async Task<IActionResult> Providers(long serviceId, DateOnly date, CancellationToken ct)
    {
        var availability = await service.Availability(serviceId, date, ct);
        var desks = await counters.List(serviceId, null, ct);
        var item = Found(await catalog.Find(serviceId, ct));
        var today = date == scope.Today;
        var effective = calendar.ServiceDay(item, (byte)date.DayOfWeek);
        var holiday = calendar.Holiday(date);
        var isOpenDay = item.IsActive && holiday == null && effective.IsOpen;
        var available = availability.IsOpen && availability.Remaining > 0 && item.Appointments && scope.Organization.Appointments;
        var reserved = (await tokens.Reserved(serviceId, date, ct)).ToHashSet();

        var activeDesks = desks.Where(c => c.IsActive && (!today || !c.Offline)).ToList();
        if (today) await scope.Activate(serviceId, ct);
        var waitingList = today ? await queue.WaitingQueue(serviceId, date, ct) : [];
        int? estimatedWait = null;
        if (today && isOpenDay && activeDesks.Count > 0)
        {
            var samples = await reports.Recent(serviceId, ct);
            int duration = calendar.EffectiveDuration(item, samples);
            var lanes = activeDesks
                .Select(c => new Lane(c.CounterId, calendar.Windows(item, date, c), ServiceCalendar.ReadyAt(c, duration, scope.Now)))
                .ToArray();
            var start = WaitingTimeEstimator.Start(lanes, waitingList, null, duration);
            if (start.HasValue)
                estimatedWait = Math.Max(0, start.Value - Window.Minute(scope.Now));
        }

        var nextBreak = isOpenDay
            ? effective.Breaks
                .Where(b => !today || b.End > scope.Now)
                .OrderBy(b => b.Start)
                .FirstOrDefault()
            : null;

        return Ok(new
        {
            scope.Today,
            availability.Remaining,
            availability.IsOpen,
            availability.HolidayName,
            availability.Reason,
            Opens = isOpenDay ? effective.Opens : (TimeOnly?)null,
            Closes = isOpenDay ? effective.Closes : (TimeOnly?)null,
            AverageMinutes = item.EstimatedDurationMinutes,
            WaitingCount = today ? waitingList.Count : 0,
            AvailableCounters = today
                ? activeDesks.Count(c => item.IsActive && calendar.OpenNow(item, c) && !c.Tokens.Any(t => t.OccupiesCounter))
                : activeDesks.Count(c => isOpenDay && calendar.Windows(item, date, c).Any(w => w.Length >= calendar.Duration(item))),
            EstimatedWaitMinutes = estimatedWait,
            NextBreak = nextBreak,
            Providers = activeDesks.Where(_ => available).Select(c => new
            {
                c.CounterId, c.Name,
                Slots = calendar.Slots(item, date, c).Where(time => !reserved.Contains((c.CounterId, time)))
            })
        });
    }

    public record Preview(Hours Hours, [Range(1, CalendarRules.MinutesPerDay)] int Minutes, long? ServiceId);

    [HttpPost(ApiRoutes.Capacity)]
    [Authorize(Policy = Policies.ManageServices)]
    public async Task<IActionResult> Capacity(Preview input, CancellationToken ct)
    {
        var day = input.Hours;
        Window.Validate(day.Opens, day.Closes, day.Breaks);
        var windows = ServiceCalendar.Intervals(day.Opens, day.Closes, day.Breaks, null);
        int working = windows.Sum(w => w.Length);
        int totalMinutes = (int)(day.Closes - day.Opens).TotalMinutes;
        int? total = null;
        if (input.ServiceId is long id)
            total = (await counters.List(id, null, ct)).Where(c => c.IsActive && !c.Offline)
                .Sum(c => ServiceCalendar.Intervals(day.Opens, day.Closes, day.Breaks, c).Sum(w => w.Length / input.Minutes));
        return Ok(new
        {
            working,
            TotalMinutes = totalMinutes,
            BreakMinutes = totalMinutes - working,
            Capacity = windows.Sum(w => w.Length / input.Minutes),
            total
        });
    }

    [HttpPost(ApiRoutes.Services)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Create(ServiceRequest request, CancellationToken ct) => service.Create(request, ct);

    [HttpPut(ApiRoutes.Service)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Update(long serviceId, ServiceRequest request, CancellationToken ct) => service.Update(serviceId, request, ct);

    [HttpPatch(ApiRoutes.ServiceStatus)]
    [Authorize(Policy = Policies.ManageServices)]
    public Task<ServiceInfo> Status(long serviceId, StatusRequest request, CancellationToken ct) => service.Status(serviceId, request, ct);

    [HttpGet(ApiRoutes.Availability)]
    [Authorize(Policy = Policies.BookTokens)]
    public Task<Availability> Availability(long serviceId, DateOnly date, CancellationToken ct) => service.Availability(serviceId, date, ct);

}
