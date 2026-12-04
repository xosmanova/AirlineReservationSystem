using AirlineReservation.Application.DTOs.Airline;
using AirlineReservation.Application.DTOs.Airport;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Rules;

namespace AirlineReservation.Application.DTOs.Flight;

public class FlightDto
{
    public int Id { get; set; }
    public string FlightNumber { get; set; } = string.Empty;
    public int AirlineId { get; set; }
    public AirlineDto? Airline { get; set; }
    public int AircraftId { get; set; }
    public string AircraftModel { get; set; } = string.Empty;
    public int TotalSeats { get; set; }
    public int AvailableSeatsCount { get; set; }
    public int DepartureAirportId { get; set; }
    public AirportDto? DepartureAirport { get; set; }
    public int ArrivalAirportId { get; set; }
    public AirportDto? ArrivalAirport { get; set; }
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public int Stops { get; set; }
    public decimal BasePrice { get; set; }

    /// <summary>
    /// Lowest price a seat on this flight can have, computed by <c>IPricingService</c> for a standard
    /// economy seat (multiplier 1.0, no window/aisle fee), including the last-minute demand multiplier.
    /// Set by flight search only; null in other responses.
    /// </summary>
    public decimal? StartingPrice { get; set; }
    public FlightStatus Status { get; set; }

    /// <summary>Statuses the flight may move to next (FlightStatusTransitions); empty for Landed and Cancelled.</summary>
    public IReadOnlyList<FlightStatus> AllowedNextStatuses => FlightStatusTransitions.AllowedFrom(Status);

    /// <summary>Whether PUT /flights/{id} (aircraft, times, price) is allowed: Scheduled or Delayed only.</summary>
    public bool CanEditDetails => FlightStatusTransitions.AllowsDetailsEdit(Status);

    // Computed properties for frontend and mobile convenience
    public TimeSpan Duration => ArrivalTimeUtc > DepartureTimeUtc ? ArrivalTimeUtc - DepartureTimeUtc : TimeSpan.Zero;
    public int DurationMinutes => (int)Duration.TotalMinutes;
}
