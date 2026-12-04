namespace AirlineReservation.Application.DTOs.Flight;

/// <summary>
/// Schedule, aircraft and base price changes for an existing flight.
/// The status is not part of this payload: it changes only through
/// <c>/flights/{id}/status</c> and <c>/flights/{id}/cancel</c>, which apply the booking and refund rules.
/// </summary>
public class UpdateFlightDto
{
    public int AircraftId { get; set; }
    public DateTime DepartureTimeUtc { get; set; }
    public DateTime ArrivalTimeUtc { get; set; }
    public decimal BasePrice { get; set; }
}
