namespace DigitalQueue.Services;

public sealed class ServiceQueryService(
    IServiceManagementService serviceManagement,
    ICounterRepository counters,
    ITokenRepository tokens,
    IQueueRepository queue,
    IReportRepository reports,
    RequestScope scope,
    IServiceRepository catalog,
    ServiceCalendar calendar) : IServiceQueryService
{
    public BookingWindowResponse BookingWindow()
    {
        var holidays = scope.Organization.Holidays
            .Where(h => h.Date >= scope.Today && h.Date <= scope.LastDate)
            .OrderBy(h => h.Date)
            .Select(h => new HolidayItem(h.Name, h.Date))
            .ToArray();
        return new BookingWindowResponse(scope.Today, scope.LastDate, holidays);
    }

    public async Task<ServicePerformance[]> Performance(CancellationToken cancellationToken)
    {
        var services = await catalog.List(false, null, cancellationToken);
        var serviceCounters = await counters.List(null, null, cancellationToken);
        await scope.Activate(null, cancellationToken);
        var waiting = await queue.WaitingCounts(scope.Today, cancellationToken);
        var result = new List<ServicePerformance>(services.Count);
        foreach (var queueService in services)
        {
            var samples = (await reports.Recent(queueService.ServiceId, cancellationToken))
                .Where(minutes => minutes > 0)
                .ToArray();
            double? actual = samples.Length >= CalendarRules.MinimumSamplesForActualAverage
                ? Math.Round(samples.Average(), 1)
                : null;
            result.Add(new ServicePerformance
            {
                ServiceId = queueService.ServiceId,
                Name = queueService.Name,
                IsActive = queueService.IsActive,
                ConfiguredMinutes = queueService.EstimatedDurationMinutes,
                ActualAverageMinutes = actual,
                SampleCount = samples.Length,
                ActiveCounters = serviceCounters.Count(c => c.ServiceId == queueService.ServiceId && c.IsActive && !c.Offline),
                WaitingCount = waiting.GetValueOrDefault(queueService.ServiceId)
            });
        }
        return result.ToArray();
    }

    public async Task<ProviderAvailability> Providers(
        long serviceId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var availability = await serviceManagement.Availability(serviceId, date, cancellationToken);
        var serviceCounters = await counters.List(serviceId, null, cancellationToken);
        var queueService = Found(await catalog.Find(serviceId, cancellationToken));
        var isToday = date == scope.Today;
        var effective = calendar.ServiceDay(queueService, (byte)date.DayOfWeek);
        var holiday = calendar.Holiday(date);
        var isOpenDay = queueService.IsActive && holiday == null && effective.IsOpen;
        var canBookAppointments = availability.IsOpen
            && availability.Remaining > 0
            && queueService.Appointments
            && scope.Organization.Appointments;
        var reserved = (await tokens.Reserved(serviceId, date, cancellationToken)).ToHashSet();

        var activeCounters = serviceCounters.Where(c => c.IsActive && (!isToday || !c.Offline)).ToList();
        if (isToday)
        {
            await scope.Activate(serviceId, cancellationToken);
        }

        var waitingList = isToday ? await queue.WaitingQueue(serviceId, date, cancellationToken) : [];
        int? estimatedWait = null;
        if (isToday && isOpenDay && activeCounters.Count > 0)
        {
            var samples = await reports.Recent(serviceId, cancellationToken);
            var duration = calendar.EffectiveDuration(queueService, samples);
            var lanes = BuildLanes(queueService, activeCounters, duration);
            var demand = new WaitingDemand(waitingList, ProviderId: null);
            var start = WaitingTimeEstimator.Start(lanes, demand, duration);
            if (start.HasValue)
            {
                estimatedWait = Math.Max(0, start.Value - Window.Minute(scope.Now));
            }
        }

        var nextBreak = isOpenDay
            ? effective.Breaks
                .Where(b => !isToday || b.End > scope.Now)
                .OrderBy(b => b.Start)
                .FirstOrDefault()
            : null;

        var availableCounters = isToday
            ? activeCounters.Count(counter => queueService.IsActive && calendar.OpenNow(queueService, counter)
                && !counter.Tokens.Any(token => token.OccupiesCounter))
            : activeCounters.Count(counter => isOpenDay && calendar.Windows(queueService, date, counter)
                .Any(window => window.Length >= calendar.Duration(queueService)));

        IEnumerable<ProviderSlots> providers = canBookAppointments
            ? activeCounters.Select(counter => new ProviderSlots(
                counter.CounterId,
                counter.Name,
                calendar.Slots(queueService, date, counter).Where(time => !reserved.Contains((counter.CounterId, time)))))
            : [];

        return new ProviderAvailability
        {
            Today = scope.Today,
            Remaining = availability.Remaining,
            IsOpen = availability.IsOpen,
            HolidayName = availability.HolidayName,
            Reason = availability.Reason,
            Opens = isOpenDay ? effective.Opens : null,
            Closes = isOpenDay ? effective.Closes : null,
            AverageMinutes = queueService.EstimatedDurationMinutes,
            WaitingCount = waitingList.Count,
            AvailableCounters = availableCounters,
            EstimatedWaitMinutes = estimatedWait,
            NextBreak = nextBreak,
            Providers = providers
        };
    }

    public async Task<CapacityResponse> Capacity(
        CapacityPreview input,
        CancellationToken cancellationToken)
    {
        var day = input.Hours;
        Window.Validate(day.Opens, day.Closes, day.Breaks);
        var hours = new OperatingHours(day.Opens, day.Closes, day.Breaks);
        var windows = ServiceCalendar.Intervals(hours, null);
        int working = windows.Sum(w => w.Length);
        int totalMinutes = (int)(day.Closes - day.Opens).TotalMinutes;
        int? total = null;
        if (input.ServiceId is long serviceId)
        {
            var serviceCounters = await counters.List(serviceId, null, cancellationToken);
            // Partial slots cannot be combined across breaks or counters.
            total = serviceCounters
                .Where(counter => counter.IsActive && !counter.Offline)
                .Sum(counter => ServiceCalendar.Intervals(hours, counter)
                    .Sum(window => window.Length / input.Minutes));
        }

        return new CapacityResponse
        {
            Working = working,
            TotalMinutes = totalMinutes,
            BreakMinutes = totalMinutes - working,
            Capacity = windows.Sum(window => window.Length / input.Minutes),
            Total = total
        };
    }

    private Lane[] BuildLanes(Service queueService, List<Counter> activeCounters, int duration)
    {
        return activeCounters
            .Select(counter => new Lane(
                counter.CounterId,
                calendar.Windows(queueService, scope.Today, counter),
                ServiceCalendar.ReadyAt(counter, duration, scope.Now)))
            .ToArray();
    }
}
