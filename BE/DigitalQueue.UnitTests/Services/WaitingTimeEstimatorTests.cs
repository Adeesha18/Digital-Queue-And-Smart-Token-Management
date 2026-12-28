using DigitalQueue.Common.Models;
using DigitalQueue.Data.Entities;
using DigitalQueue.Services;

namespace DigitalQueue.UnitTests.Services;

public class WaitingTimeEstimatorTests
{
    private static readonly Window[] Hours = [new(540, 780), new(840, 1020)];
    private readonly Lane[] busy = [new(1, Hours, 605), new(2, Hours, 610)];

    [Theory]
    [InlineData(750, 4, 850)] // Four tickets and lunch
    [InlineData(775, 0, 840)] // Cannot straddle lunch
    [InlineData(1015, 0, null)] // Too late for a full appointment
    public void Start_RespectsBreaksAndClosingTime(int ready, int waiting, int? expected)
    {
        var lane = new Lane(1, Hours, ready);
        var demand = new WaitingDemand(new long?[waiting], null);
        Assert.Equal(expected, WaitingTimeEstimator.Start([lane], demand, 10));
    }

    [Fact]
    public void Start_NoOnlineCounterReturnsNull()
    {
        Assert.Null(WaitingTimeEstimator.Start([], new WaitingDemand([], null), 10));
    }

    [Fact]
    public void Start_ProcessesSharedQueueInParallel()
    {
        var demand = new WaitingDemand([null, null, null, null], null);
        Assert.Equal(625, WaitingTimeEstimator.Start(busy, demand, 10));
    }

    [Fact]
    public void Start_ReservationsDoNotOccupyOtherCounters()
    {
        Assert.Equal(610, WaitingTimeEstimator.Start(busy, new WaitingDemand([1, 1], 2), 10));
    }

    [Fact]
    public void Start_SharedTicketUsesFirstFreeCounter()
    {
        Assert.Equal(615, WaitingTimeEstimator.Start(busy, new WaitingDemand([null], 1), 10));
    }
}
