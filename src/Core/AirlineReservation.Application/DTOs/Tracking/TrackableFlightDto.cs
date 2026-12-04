namespace AirlineReservation.Application.DTOs.Tracking;

/// <summary>
/// One entry of the public tracking flight selector: only what the selector needs to show and sort.
/// No prices, seat counts, aircraft or status details (those stay on the admin list).
/// </summary>
public sealed record TrackableFlightDto(
    int Id,
    string FlightNumber,
    string DepartureAirportCode,
    string ArrivalAirportCode,
    DateTime DepartureTimeUtc,
    DateTime ArrivalTimeUtc);
