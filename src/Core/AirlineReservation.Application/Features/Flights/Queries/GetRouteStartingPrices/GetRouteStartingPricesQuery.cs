using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetRouteStartingPrices;

/// <summary>
/// Starting prices of the cheapest upcoming flights from one airport to several destinations.
/// </summary>
/// <param name="From">Departure airport IATA code, e.g. "GYD".</param>
/// <param name="To">Comma-separated arrival airport IATA codes, e.g. "IST,DXB,LHR".</param>
public sealed record GetRouteStartingPricesQuery(string From, string To)
    : IRequest<ApiResponse<IReadOnlyList<RouteStartingPriceDto>>>
{
    public const int MaxDestinations = 10;

    /// <summary>Distinct, upper-cased arrival codes parsed from <see cref="To"/>.</summary>
    public IReadOnlyList<string> ArrivalCodes =>
        (To ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .Distinct()
            .ToList();
}
