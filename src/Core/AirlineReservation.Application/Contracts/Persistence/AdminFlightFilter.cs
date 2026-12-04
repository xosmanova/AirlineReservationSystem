using AirlineReservation.Domain.Enums;

namespace AirlineReservation.Application.Contracts.Persistence;

/// <summary>Server-side filter and page for the admin flight list.</summary>
public sealed record AdminFlightFilter(
    string? Search,
    string? OriginIata,
    string? DestinationIata,
    FlightStatus? Status,
    int Page,
    int PageSize);
