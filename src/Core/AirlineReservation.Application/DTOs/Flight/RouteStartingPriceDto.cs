namespace AirlineReservation.Application.DTOs.Flight;

/// <summary>
/// Cheapest upcoming flight on one route: its starting price (standard economy seat, PricingService),
/// and that flight's real duration and number of stops.
/// </summary>
public sealed record RouteStartingPriceDto(
    string DepartureAirportIata,
    string ArrivalAirportIata,
    int FlightId,
    decimal StartingPrice,
    int DurationMinutes,
    int Stops);
