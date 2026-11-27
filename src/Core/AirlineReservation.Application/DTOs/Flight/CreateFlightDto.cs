namespace AirlineReservation.Application.DTOs.Flight;

public class CreateFlightDto
{
    public string FlightNumber { get; set; } = string.Empty;
    public int AirlineId { get; set; }
    public int AircraftId { get; set; }
    public int DepartureAirportId { get; set; }
    public int ArrivalAirportId { get; set; }
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
    public int Stops { get; set; } = 0;
}
