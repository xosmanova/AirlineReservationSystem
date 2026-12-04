using AirlineReservation.Application.Features.Flights.Queries.GetAdminFlights;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class GetAdminFlightsQueryValidatorTests
{
    private readonly GetAdminFlightsQueryValidator _validator = new();

    [Fact]
    public void Defaults_AreValid()
    {
        Assert.True(_validator.Validate(new GetAdminFlightsQuery()).IsValid);
    }

    [Fact]
    public void AllFilters_WithinLimits_AreValid()
    {
        var query = new GetAdminFlightsQuery("J2-101", "GYD", "IST", FlightStatus.Delayed, Page: 3, PageSize: 100);

        Assert.True(_validator.Validate(query).IsValid);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void InvalidPaging_IsRejected(int page, int pageSize)
    {
        Assert.False(_validator.Validate(new GetAdminFlightsQuery(Page: page, PageSize: pageSize)).IsValid);
    }

    [Fact]
    public void TooLongSearchOrAirportCode_IsRejected()
    {
        Assert.False(_validator.Validate(new GetAdminFlightsQuery(Search: new string('a', 101))).IsValid);
        Assert.False(_validator.Validate(new GetAdminFlightsQuery(Origin: "GYDX")).IsValid);
        Assert.False(_validator.Validate(new GetAdminFlightsQuery(Destination: "ISTX")).IsValid);
    }

    [Fact]
    public void UnknownStatus_IsRejected()
    {
        Assert.False(_validator.Validate(new GetAdminFlightsQuery(Status: (FlightStatus)999)).IsValid);
    }
}
