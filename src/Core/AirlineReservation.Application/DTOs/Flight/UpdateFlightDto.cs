using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.DTOs.Flight;

public class UpdateFlightDto
{
    public int AircraftId { get; set; }
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
    public FlightStatus Status { get; set; }
}
