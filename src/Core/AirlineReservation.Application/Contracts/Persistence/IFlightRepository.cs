using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Contracts.Persistence;

/// <summary>
/// Flight-specific repository contract for search and detail queries.
/// </summary>
public interface IFlightRepository : IGenericRepository<Flight>
{
    /// <summary>
    /// Sellable flights of one route within [startUtc, endUtc) that still have enough free seats.
    /// Price filtering, sorting and paging are done by the caller on the PricingService-computed
    /// starting price, so this query applies only the price-independent filters.
    /// </summary>
    Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(
        int departureAirportId,
        int arrivalAirportId,
        DateTime startUtc,
        DateTime endUtc,
        DateTime nowUtc,
        int passengersCount = 1,
        int? airlineId = null,
        int? maxStops = null,
        CancellationToken cancellationToken = default);

    Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default);

    Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<Flight?> GetConflictingFlightAsync(
        int aircraftId,
        DateTime departureTimeUtc,
        DateTime arrivalTimeUtc,
        int? excludeFlightId = null,
        TimeSpan? turnaroundBuffer = null,
        CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);

    Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<FlightRouteSummaryDto>>([]);

    Task<Flight?> GetCheapestUpcomingFlightAsync(
        DateTime nowUtc,
        DateTime untilUtc,
        IReadOnlyCollection<int>? departureAirportIds = null,
        IReadOnlyCollection<int>? arrivalAirportIds = null,
        CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);

    Task<FlightCateringSummaryData?> GetFlightCateringSummaryAsync(
        int flightId,
        CancellationToken cancellationToken = default) => Task.FromResult<FlightCateringSummaryData?>(null);
}
