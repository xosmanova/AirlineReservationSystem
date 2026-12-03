using AirlineReservation.Application.Features.Bookings;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Bookings;

public class BookingMappingExtensionsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ToDetailsDto_CopiesRealStopsOfTheBookedFlight(int stops)
    {
        var flight = new Flight { Id = 7, FlightNumber = "J2-801", Stops = stops };
        var booking = new Booking
        {
            Id = 1,
            PnrCode = "ABC123",
            Status = BookingStatus.Confirmed,
            Tickets = [new Ticket { Id = 1, FlightId = flight.Id, Flight = flight }]
        };

        var dto = booking.ToDetailsDto();

        Assert.Equal(stops, dto.Stops);
    }

    [Fact]
    public void ToDetailsDto_WithoutFlight_HasNoStops()
    {
        var booking = new Booking { Id = 1, PnrCode = "ABC123", Status = BookingStatus.Confirmed };

        var dto = booking.ToDetailsDto();

        Assert.Null(dto.Stops);
    }
}
