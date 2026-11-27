namespace AirlineReservation.Application.DTOs.Flight;

public sealed record FlightRouteSummaryDto(
    int DepartureAirportId,
    string DepartureAirportIata,
    string DepartureCity,
    string DepartureAirportName,
    int ArrivalAirportId,
    string ArrivalAirportIata,
    string ArrivalCity,
    string ArrivalAirportName,
    int FlightCount,
    decimal AveragePrice,
    decimal MinPrice,
    decimal MaxPrice
);
