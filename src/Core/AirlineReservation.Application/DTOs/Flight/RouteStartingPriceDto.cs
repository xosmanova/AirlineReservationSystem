namespace AirlineReservation.Application.DTOs.Flight;

/// <summary>
/// Cheapest upcoming flight on one route: its starting price (standard economy seat, PricingService),
/// and that flight's real duration, number of stops and departure date (business local day,
/// the same day the flight search uses).
/// </summary>
public sealed record RouteStartingPriceDto(
    string DepartureAirportIata,
    string ArrivalAirportIata,
    int FlightId,
    DateOnly DepartureDateLocal,
    decimal StartingPrice,
    int DurationMinutes,
    int Stops);
