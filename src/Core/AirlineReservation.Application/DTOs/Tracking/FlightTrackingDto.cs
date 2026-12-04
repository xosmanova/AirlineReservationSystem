namespace AirlineReservation.Application.DTOs.Tracking;

/// <summary>
/// Telemetry and route data for live flight tracking.
/// </summary>
public class FlightTrackingDto
{
    public int FlightId { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public string AirlineName { get; set; } = string.Empty;
    public string AircraftModel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // "Scheduled", "EnRoute", "Landed", "Cancelled"

    // Origin airport
    public string DepartureAirportCode { get; set; } = string.Empty;
    public string DepartureAirportName { get; set; } = string.Empty;
    public string DepartureCity { get; set; } = string.Empty;
    public double DepartureLatitude { get; set; }
    public double DepartureLongitude { get; set; }
    public DateTime DepartureTimeUtc { get; set; }

    // Destination airport
    public string ArrivalAirportCode { get; set; } = string.Empty;
    public string ArrivalAirportName { get; set; } = string.Empty;
    public string ArrivalCity { get; set; } = string.Empty;
    public double ArrivalLatitude { get; set; }
    public double ArrivalLongitude { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }

    // Live position telemetry
    public double CurrentLatitude { get; set; }
    public double CurrentLongitude { get; set; }
    public double Bearing { get; set; }             // Direction heading in degrees (0 - 360)
    public double ProgressPercentage { get; set; }   // 0.0 to 100.0%
    public double AltitudeMeters { get; set; }       // In meters (e.g. 10500)
    public double SpeedKmh { get; set; }             // In km/h (e.g. 860)

    // Duration & Distance
    public int TotalDurationMinutes { get; set; }
    public int ElapsedMinutes { get; set; }
    public int RemainingMinutes { get; set; }
    public double TotalDistanceKm { get; set; }
    public double RemainingDistanceKm { get; set; }
    public DateTime EtaUtc { get; set; }

    // Polyline coordinates for client map rendering
    public List<GeoPointDto> RouteCoordinates { get; set; } = [];
}

/// <summary>
/// Geographic waypoint coordinates (lat, lon).
/// </summary>
public record GeoPointDto(double Latitude, double Longitude);
