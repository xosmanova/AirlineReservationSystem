using AirlineReservation.Admin.Models.Airlines;
using AirlineReservation.Admin.Models.Airports;

namespace AirlineReservation.Admin.Models.Flights;

public class FlightItemViewModel
{
    private string _airlineName = string.Empty;
    private string _airlineCode = string.Empty;
    private string _departureAirportIata = string.Empty;
    private string _departureCity = string.Empty;
    private string _arrivalAirportIata = string.Empty;
    private string _arrivalCity = string.Empty;

    public int Id { get; set; }
    public string FlightNumber { get; set; } = string.Empty;

    public int AirlineId { get; set; }
    public AirlineItemViewModel? Airline { get; set; }

    public string AirlineName
    {
        get => !string.IsNullOrEmpty(Airline?.Name) ? Airline.Name : _airlineName;
        set => _airlineName = value ?? string.Empty;
    }

    public string AirlineCode
    {
        get => !string.IsNullOrEmpty(Airline?.Code) ? Airline.Code : _airlineCode;
        set => _airlineCode = value ?? string.Empty;
    }

    public int AircraftId { get; set; }
    public string AircraftModel { get; set; } = string.Empty;

    public int DepartureAirportId { get; set; }
    public AirportItemViewModel? DepartureAirport { get; set; }

    public string DepartureAirportIata
    {
        get => !string.IsNullOrEmpty(DepartureAirport?.IataCode) ? DepartureAirport.IataCode : _departureAirportIata;
        set => _departureAirportIata = value ?? string.Empty;
    }

    public string DepartureCity
    {
        get => !string.IsNullOrEmpty(DepartureAirport?.City) ? DepartureAirport.City : _departureCity;
        set => _departureCity = value ?? string.Empty;
    }

    public int ArrivalAirportId { get; set; }
    public AirportItemViewModel? ArrivalAirport { get; set; }

    public string ArrivalAirportIata
    {
        get => !string.IsNullOrEmpty(ArrivalAirport?.IataCode) ? ArrivalAirport.IataCode : _arrivalAirportIata;
        set => _arrivalAirportIata = value ?? string.Empty;
    }

    public string ArrivalCity
    {
        get => !string.IsNullOrEmpty(ArrivalAirport?.City) ? ArrivalAirport.City : _arrivalCity;
        set => _arrivalCity = value ?? string.Empty;
    }

    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }

    public int Stops { get; set; }
    public decimal BasePrice { get; set; }
    public FlightStatus Status { get; set; }

    /// <summary>Next statuses the API allows (its transition rules); the admin never computes them itself.</summary>
    public List<FlightStatus> AllowedNextStatuses { get; set; } = [];

    /// <summary>Whether the API accepts an edit of aircraft, times and price (Scheduled/Delayed only).</summary>
    public bool CanEditDetails { get; set; }

    public bool CanCancel => AllowedNextStatuses.Contains(FlightStatus.Cancelled);

    public int AvailableSeatsCount { get; set; }
    public int TotalSeats { get; set; }

    public TimeSpan Duration => ArrivalTimeUtc > DepartureTimeUtc ? ArrivalTimeUtc - DepartureTimeUtc : TimeSpan.Zero;
}
