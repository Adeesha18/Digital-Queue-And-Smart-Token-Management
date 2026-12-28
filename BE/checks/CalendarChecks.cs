#:property PublishAot=false
#:project ../DigitalQueue/DigitalQueue.csproj

using DigitalQueue.Common.Models;
using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    Console.WriteLine($"PASS {description}");
}

var lunch = new ServiceBreak("Lunch", new(13, 0), new(14, 0));
var hours = ServiceCalendar.Intervals(new OperatingHours(new(9, 0), new(17, 0), [lunch]), null);
Check(hours.SequenceEqual([new Window(540, 780), new Window(840, 1020)]), "Closed during lunch");
var desk = new Counter { Opens = new(10, 0), Closes = new(16, 0),
    Breaks = [new("Rest", new(12, 45), new(13, 15))] };
var combined = ServiceCalendar.Intervals(new OperatingHours(new(9, 0), new(17, 0), [lunch]), desk);
Check(combined.SequenceEqual([new Window(600, 765), new Window(840, 960)]), "Counter limits and overlapping service breaks");
Check(combined.Sum(w => w.Length / 30) == 9, "Capacity excludes partial intervals");

var lane = new Lane(1, hours, 750);
Check(WaitingTimeEstimator.Start([lane], new WaitingDemand([null, null, null, null], null), 10) == 850,
    "12:30 plus four tickets and lunch gives 14:10");
Check(WaitingTimeEstimator.Start([lane with { Ready = 775 }], new WaitingDemand([], null), 10) == 840, "Do not straddle a break");
Check(WaitingTimeEstimator.Start([lane with { Ready = 1015 }], new WaitingDemand([], null), 10) == null, "Insufficient time before close");
Check(WaitingTimeEstimator.Start([], new WaitingDemand([], null), 10) == null, "No online counter");
Lane[] busy = [new(1, hours, 605), new(2, hours, 610)];
Check(WaitingTimeEstimator.Start(busy, new WaitingDemand([null, null, null, null], null), 10) == 625, "Parallel busy counters");
Check(WaitingTimeEstimator.Start(busy, new WaitingDemand([1, 1], 2), 10) == 610, "Reservations never consume another desk");
Check(WaitingTimeEstimator.Start(busy, new WaitingDemand([null], 1), 10) == 615, "Shared ticket occupies first free desk");
try
{
    Window.Validate(new(9, 0), new(17, 0), [lunch, lunch]);
    throw new InvalidOperationException("Overlapping breaks accepted");
}
catch (RequestFailure failure) when (failure.Status == 400)
{
    Console.WriteLine("PASS overlapping breaks rejected");
}

var org = new ServiceProvider
{
    Name = "General Hospital",
    Opens = new(9, 0),
    Closes = new(18, 0),
    WorkingDays = Enumerable.Range(0, 7).Select(d => new OrganizationWorkingDay
    {
        DayOfWeek = (byte)d,
        IsOpen = d != 0,
        Opens = new(9, 0),
        Closes = d == 6 ? new(14, 0) : new(18, 0)
    }).ToList(),
    Holidays = [new OrganizationHoliday { Name = "Republic Day", Date = new(2027, 1, 26) }]
};
var scope = new RequestScope(null!, TimeZoneInfo.Utc, null!, null!);
scope.Initialize(org);
var calendar = new ServiceCalendar(scope);

var inherited = new Service
{
    Name = "General Consultation",
    IsActive = true,
    EstimatedDurationMinutes = 15,
    InheritOrganizationHours = true,
    Schedule = [new ServiceSchedule { DayOfWeek = 1, IsOpen = true, Opens = new(8, 0), Closes = new(20, 0), Breaks = [lunch] }]
};
Check(calendar.Windows(inherited, new(2027, 1, 25)).SequenceEqual([new Window(540, 780), new Window(840, 1080)]),
    "Inheriting service uses org Monday hours (09:00-18:00) plus service lunch break");
Check(calendar.Windows(inherited, new(2027, 1, 24)).Length == 0,
    "Organization closed Sunday closes inheriting service");
Check(calendar.Windows(inherited, new(2027, 1, 26)).Length == 0,
    "Organization holiday closes service");
Check(calendar.ClosureReason(inherited, new(2027, 1, 26)) == "Closed for Republic Day holiday.",
    "Holiday closure reason includes holiday name");
Check(calendar.EffectiveDuration(inherited, [12, 16, 14, 13]) == 15,
    "Fewer than 5 samples uses configured service duration");
Check(calendar.EffectiveDuration(inherited, [12, 16, 14, 13, 15]) == 14,
    "5+ samples uses historical average without modifying configured duration");
try
{
    calendar.ValidateCounter(inherited, new Counter { Opens = new(8, 0), Closes = new(17, 0) });
    throw new InvalidOperationException("Counter outside service hours accepted");
}
catch (RequestFailure failure) when (failure.Status == 400)
{
    Console.WriteLine("PASS counter outside service hours rejected");
}


var shifted = new Window(545, 605);
Check(!shifted.ContainsSlot(555, 15), "An opening-time shift cannot strand a reservation between slots");
Check(shifted.ContainsSlot(590, 15), "A full aligned appointment may finish exactly at closing");
Check(!shifted.ContainsSlot(605, 15), "An appointment cannot start at closing");
