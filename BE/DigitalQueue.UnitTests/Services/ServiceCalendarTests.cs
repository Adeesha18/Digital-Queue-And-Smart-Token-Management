using DigitalQueue.Common.Models;
using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

namespace DigitalQueue.UnitTests.Services;

public class ServiceCalendarTests
{
    private static readonly ServiceBreak Lunch = new("Lunch", new(13, 0), new(14, 0));
    private readonly ServiceCalendar calendar;
    private readonly Service inherited;

    public ServiceCalendarTests()
    {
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
        calendar = new ServiceCalendar(scope);

        inherited = new Service
        {
            Name = "General Consultation",
            IsActive = true,
            EstimatedDurationMinutes = 15,
            InheritOrganizationHours = true,
            Schedule = [new ServiceSchedule { DayOfWeek = 1, IsOpen = true, Opens = new(8, 0), Closes = new(20, 0), Breaks = [Lunch] }]
        };
    }

    [Fact]
    public void Intervals_ExcludeLunch()
    {
        var hours = new OperatingHours(new(9, 0), new(17, 0), [Lunch]);
        Assert.Equal([new Window(540, 780), new Window(840, 1020)], ServiceCalendar.Intervals(hours, null));
    }

    private static Window[] CounterWindows()
    {
        var hours = new OperatingHours(new(9, 0), new(17, 0), [Lunch]);
        var counter = new Counter
        {
            Opens = new(10, 0),
            Closes = new(16, 0),
            Breaks = [new("Rest", new(12, 45), new(13, 15))]
        };
        return ServiceCalendar.Intervals(hours, counter);
    }

    [Fact]
    public void Intervals_MergeOverlappingBreaksWithinCounterHours()
    {
        Assert.Equal([new Window(600, 765), new Window(840, 960)], CounterWindows());
    }

    [Fact]
    public void Capacity_ExcludesPartialSlots()
    {
        Assert.Equal(9, CounterWindows().Sum(window => window.Length / 30));
    }

    [Fact]
    public void Validate_RejectsOverlappingBreaks()
    {
        var error = Assert.Throws<RequestFailure>(() => Window.Validate(new(9, 0), new(17, 0), [Lunch, Lunch]));
        Assert.Equal(400, error.Status);
    }

    [Fact]
    public void Windows_InheritMondayHoursAndKeepServiceBreaks()
    {
        var windows = calendar.Windows(inherited, new(2027, 1, 25));
        Assert.Equal([new Window(540, 780), new Window(840, 1080)], windows);
    }

    [Theory]
    [InlineData(24)] // Sunday
    [InlineData(26)] // Holiday
    public void Windows_ClosedDaysHaveNoSlots(int day)
    {
        Assert.Empty(calendar.Windows(inherited, new(2027, 1, day)));
    }

    [Fact]
    public void ClosureReason_IncludesHolidayName()
    {
        Assert.Equal("Closed for Republic Day holiday.", calendar.ClosureReason(inherited, new(2027, 1, 26)));
    }

    [Fact]
    public void EffectiveDuration_UsesConfiguredDurationBelowFiveSamples()
    {
        Assert.Equal(15, calendar.EffectiveDuration(inherited, [12, 16, 14, 13]));
    }

    [Fact]
    public void EffectiveDuration_UsesAverageWithoutChangingConfiguredDuration()
    {
        Assert.Equal(14, calendar.EffectiveDuration(inherited, [12, 16, 14, 13, 15]));
        Assert.Equal(15, inherited.EstimatedDurationMinutes);
    }

    [Fact]
    public void ValidateCounter_RejectsHoursOutsideServiceSchedule()
    {
        var counter = new Counter { Opens = new(8, 0), Closes = new(17, 0) };
        var error = Assert.Throws<RequestFailure>(() => calendar.ValidateCounter(inherited, counter));
        Assert.Equal(400, error.Status);
    }

    [Theory]
    [InlineData(555, false)] // Misaligned after opening time shifted
    [InlineData(590, true)]  // Ends at closing
    [InlineData(605, false)] // Starts at closing
    public void ContainsSlot_RequiresAlignedFullAppointment(int start, bool expected)
    {
        var window = new Window(545, 605);
        Assert.Equal(expected, window.ContainsSlot(start, 15));
    }
}
