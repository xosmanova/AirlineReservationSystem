using AirlineReservation.Application.Common.Services;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Services;

public class TrackingServiceTests
{
    private readonly TrackingService _sut = new();

    private static Flight CreateFlight(
        DateTime departureUtc,
        DateTime arrivalUtc,
        FlightStatus status = FlightStatus.Scheduled)
    {
        var depAirport = new Airport
        {
            Id = 1,
            IataCode = "GYD",
            Name = "Heydar Aliyev International Airport",
            City = "Baku",
            Latitude = 40.4675,
            Longitude = 50.0467
        };

        var arrAirport = new Airport
        {
            Id = 2,
            IataCode = "IST",
            Name = "Istanbul Airport",
            City = "Istanbul",
            Latitude = 41.2753,
            Longitude = 28.7519
        };

        return new Flight
        {
            Id = 101,
            FlightNumber = "J2-101",
            DepartureAirport = depAirport,
            DepartureAirportId = depAirport.Id,
            ArrivalAirport = arrAirport,
            ArrivalAirportId = arrAirport.Id,
            DepartureTimeUtc = departureUtc,
            ArrivalTimeUtc = arrivalUtc,
            Status = status,
            Airline = new Airline { Name = "Azerbaijan Airlines" },
            Aircraft = new Aircraft { Model = "Airbus A320neo" }
        };
    }

    [Fact]
    public void CalculateTelemetry_BeforeDeparture_ReturnsScheduledStatus_AndZeroProgress()
    {
        var dep = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var arr = dep.AddHours(3);
        var now = dep.AddMinutes(-30); // 30 minutes before departure
        var flight = CreateFlight(dep, arr);

        var result = _sut.CalculateTelemetry(flight, now);

        Assert.Equal("Scheduled", result.Status);
        Assert.Equal(0.0, result.ProgressPercentage);
        Assert.Equal(0.0, result.AltitudeMeters);
        Assert.Equal(0.0, result.SpeedKmh);
        Assert.Equal(40.4675, result.CurrentLatitude, precision: 3);
        Assert.Equal(50.0467, result.CurrentLongitude, precision: 3);
        Assert.Equal(180, result.RemainingMinutes);
        Assert.Equal(0, result.ElapsedMinutes);
    }

    [Fact]
    public void CalculateTelemetry_MidFlight_ReturnsEnRouteStatus_AndCruiseTelemetry()
    {
        var dep = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var arr = dep.AddHours(3);
        var now = dep.AddMinutes(90); // exactly halfway (50%)
        var flight = CreateFlight(dep, arr);

        var result = _sut.CalculateTelemetry(flight, now);

        Assert.Equal("EnRoute", result.Status);
        Assert.Equal(50.0, result.ProgressPercentage);
        Assert.Equal(10500.0, result.AltitudeMeters);
        Assert.Equal(860.0, result.SpeedKmh);
        Assert.Equal(90, result.RemainingMinutes);
        Assert.Equal(90, result.ElapsedMinutes);
        Assert.NotEmpty(result.RouteCoordinates);
    }

    [Fact]
    public void CalculateTelemetry_AfterArrival_ReturnsLandedStatus_And100PercentProgress()
    {
        var dep = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var arr = dep.AddHours(3);
        var now = arr.AddMinutes(15); // 15 minutes after arrival
        var flight = CreateFlight(dep, arr);

        var result = _sut.CalculateTelemetry(flight, now);

        Assert.Equal("Landed", result.Status);
        Assert.Equal(100.0, result.ProgressPercentage);
        Assert.Equal(0.0, result.AltitudeMeters);
        Assert.Equal(0.0, result.SpeedKmh);
        Assert.Equal(41.2753, result.CurrentLatitude, precision: 3);
        Assert.Equal(28.7519, result.CurrentLongitude, precision: 3);
        Assert.Equal(0, result.RemainingMinutes);
    }

    [Fact]
    public void CalculateTelemetry_CancelledFlight_ReturnsCancelledStatus()
    {
        var dep = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var arr = dep.AddHours(3);
        var now = dep.AddHours(1);
        var flight = CreateFlight(dep, arr, FlightStatus.Cancelled);

        var result = _sut.CalculateTelemetry(flight, now);

        Assert.Equal("Cancelled", result.Status);
    }
}
