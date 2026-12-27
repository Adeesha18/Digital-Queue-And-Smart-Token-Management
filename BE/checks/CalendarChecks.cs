#:property PublishAot=false
#:project ../DigitalQueue/DigitalQueue.csproj

using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

// Run with dotnet run --file checks/CalendarChecks.cs from BE. No database or credentials needed.
static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    Console.WriteLine($"PASS {description}");
}

var lunch = new ServiceBreak("Lunch", new(13, 0), new(14, 0));
var hours = ServiceCalendar.Intervals(new(9, 0), new(17, 0), [lunch], null);
Check(hours.SequenceEqual([new Window(540, 780), new Window(840, 1020)]), "Closed during lunch");
var desk = new Counter { Opens = new(10, 0), Closes = new(16, 0),
    Breaks = [new("Rest", new(12, 45), new(13, 15))] };
var combined = ServiceCalendar.Intervals(new(9, 0), new(17, 0), [lunch], desk);
Check(combined.SequenceEqual([new Window(600, 765), new Window(840, 960)]), "Counter limits and overlapping service breaks");
Check(combined.Sum(w => w.Length / 30) == 9, "Capacity excludes partial intervals");

var lane = new Lane(1, hours, 750);
Check(WaitingTimeEstimator.Start([lane], [null, null, null, null], null, 10) == 850,
    "12:30 plus four tickets and lunch gives 14:10");
Check(WaitingTimeEstimator.Start([lane with { Ready = 775 }], [], null, 10) == 840, "Do not straddle a break");
Check(WaitingTimeEstimator.Start([lane with { Ready = 1015 }], [], null, 10) == null, "Insufficient time before close");
Check(WaitingTimeEstimator.Start([], [], null, 10) == null, "No online counter");
Lane[] busy = [new(1, hours, 605), new(2, hours, 610)];
Check(WaitingTimeEstimator.Start(busy, [null, null, null, null], null, 10) == 625, "Parallel busy counters");
Check(WaitingTimeEstimator.Start(busy, [1, 1], 2, 10) == 610, "Reservations never consume another desk");
Check(WaitingTimeEstimator.Start(busy, [null], 1, 10) == 615, "Shared ticket occupies first free desk");
try
{
    Window.Validate(new(9, 0), new(17, 0), [lunch, lunch]);
    throw new InvalidOperationException("Overlapping breaks accepted");
}
catch (RequestFailure failure) when (failure.Status == 400)
{
    Console.WriteLine("PASS overlapping breaks rejected");
}
