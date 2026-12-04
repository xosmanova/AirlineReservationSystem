using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Rules;
using Xunit;

namespace AirlineReservation.Application.Tests.Common;

/// <summary>Pins the approved transition table: every (from, to) pair is checked, not only the allowed ones.</summary>
public class FlightStatusTransitionsTests
{
    private static readonly Dictionary<FlightStatus, FlightStatus[]> ApprovedTable = new()
    {
        [FlightStatus.Scheduled] = [FlightStatus.Delayed, FlightStatus.Boarding, FlightStatus.Cancelled],
        [FlightStatus.Delayed] = [FlightStatus.Scheduled, FlightStatus.Boarding, FlightStatus.Cancelled],
        [FlightStatus.Boarding] = [FlightStatus.Delayed, FlightStatus.Departed, FlightStatus.Cancelled],
        [FlightStatus.Departed] = [FlightStatus.Landed],
        [FlightStatus.Landed] = [],
        [FlightStatus.Cancelled] = []
    };

    public static TheoryData<FlightStatus, FlightStatus> AllPairs()
    {
        var data = new TheoryData<FlightStatus, FlightStatus>();
        foreach (var from in Enum.GetValues<FlightStatus>())
        {
            foreach (var to in Enum.GetValues<FlightStatus>())
            {
                data.Add(from, to);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void CanTransition_MatchesApprovedTable(FlightStatus from, FlightStatus to)
    {
        Assert.Equal(ApprovedTable[from].Contains(to), FlightStatusTransitions.CanTransition(from, to));
    }

    [Fact]
    public void Table_CoversEveryStatus()
    {
        Assert.Equal(Enum.GetValues<FlightStatus>().OrderBy(s => s), ApprovedTable.Keys.OrderBy(s => s));
    }

    [Theory]
    [InlineData(FlightStatus.Landed, true)]
    [InlineData(FlightStatus.Cancelled, true)]
    [InlineData(FlightStatus.Departed, false)]
    [InlineData(FlightStatus.Scheduled, false)]
    public void IsFinal_OnlyLandedAndCancelled(FlightStatus status, bool expected)
    {
        Assert.Equal(expected, FlightStatusTransitions.IsFinal(status));
    }

    [Fact]
    public void CancellableFrom_IsScheduledDelayedBoarding_NotDeparted()
    {
        Assert.Equal(
            [FlightStatus.Scheduled, FlightStatus.Delayed, FlightStatus.Boarding],
            FlightStatusTransitions.CancellableFrom.OrderBy(s => s));
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled, true)]
    [InlineData(FlightStatus.Delayed, true)]
    [InlineData(FlightStatus.Boarding, false)]
    [InlineData(FlightStatus.Departed, false)]
    [InlineData(FlightStatus.Landed, false)]
    [InlineData(FlightStatus.Cancelled, false)]
    public void AllowsDetailsEdit_OnlyScheduledAndDelayed(FlightStatus status, bool expected)
    {
        Assert.Equal(expected, FlightStatusTransitions.AllowsDetailsEdit(status));
    }

    [Fact]
    public void AllowedFrom_CannotBeMutatedByCallers()
    {
        var list = FlightStatusTransitions.AllowedFrom(FlightStatus.Scheduled);

        Assert.Throws<NotSupportedException>(() => ((IList<FlightStatus>)list).Add(FlightStatus.Landed));
    }
}
