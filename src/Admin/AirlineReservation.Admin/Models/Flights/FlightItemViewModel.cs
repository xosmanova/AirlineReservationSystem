namespace AirlineReservation.Admin.Models.Flights;

public class FlightItemViewModel
{
    public int Id { get; set; }
    public string FlightNumber { get; set; } = string.Empty;

    public int AirlineId { get; set; }
    public string AirlineName { get; set; } = string.Empty;
    public string AirlineCode { get; set; } = string.Empty;

    public int AircraftId { get; set; }
    public string AircraftModel { get; set; } = string.Empty;

    public int DepartureAirportId { get; set; }
    public string DepartureAirportIata { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;

    public int ArrivalAirportId { get; set; }
    public string ArrivalAirportIata { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;

    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }

    public int Stops { get; set; }
    public decimal BasePrice { get; set; }
    public FlightStatus Status { get; set; }

    public int AvailableSeatsCount { get; set; }
    public int TotalSeats { get; set; }

    public TimeSpan Duration => ArrivalTimeUtc > DepartureTimeUtc ? ArrivalTimeUtc - DepartureTimeUtc : TimeSpan.Zero;
}
