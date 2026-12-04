using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;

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

    /// <summary>
    /// One page of bookable upcoming flights ordered by BasePrice, then departure time and Id.
    /// The caller prices them with PricingService; BasePrice order only decides loading order.
    /// </summary>
    Task<IReadOnlyList<Flight>> GetUpcomingFlightsByBasePriceAsync(
        DateTime nowUtc,
        DateTime untilUtc,
        int skip,
        int take,
        IReadOnlyCollection<int>? departureAirportIds = null,
        IReadOnlyCollection<int>? arrivalAirportIds = null,
        CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);

    Task<FlightCateringSummaryData?> GetFlightCateringSummaryAsync(
        int flightId,
        CancellationToken cancellationToken = default) => Task.FromResult<FlightCateringSummaryData?>(null);

    /// <summary>
    /// True when the flight has at least one active ticket (TicketSpecifications.IsActive).
    /// The default implementation fails closed: a guard must never silently report "no tickets".
    /// </summary>
    Task<bool> HasActiveTicketsAsync(int flightId, CancellationToken cancellationToken = default)
        => throw new NotSupportedException($"{nameof(HasActiveTicketsAsync)} is not implemented by this repository.");

    /// <summary>
    /// Conditional update: moves the flight from <paramref name="expectedStatus"/> to <paramref name="newStatus"/>
    /// only if the stored status is still the expected one (the one the transition rule was checked against).
    /// Returns the affected row count: 0 = the status was changed meanwhile. Fails closed by default.
    /// </summary>
    Task<int> TryChangeStatusAtomicAsync(int flightId, FlightStatus expectedStatus, FlightStatus newStatus, DateTime updatedAtUtc, CancellationToken cancellationToken = default)
        => throw new NotSupportedException($"{nameof(TryChangeStatusAtomicAsync)} is not implemented by this repository.");

    /// <summary>
    /// Flights for the public tracking selector: not cancelled, departing no later than
    /// <paramref name="departsBeforeUtc"/> and arriving no earlier than <paramref name="arrivesAfterUtc"/>,
    /// plus <paramref name="includeFlightId"/> when given (a flight opened by link). At most <paramref name="maxCount"/>.
    /// </summary>
    Task<IReadOnlyList<TrackableFlightDto>> GetTrackableFlightsAsync(
        DateTime departsBeforeUtc,
        DateTime arrivesAfterUtc,
        int? includeFlightId,
        int maxCount,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException($"{nameof(GetTrackableFlightsAsync)} is not implemented by this repository.");

    /// <summary>
    /// One page of the admin flight list, filtered and sorted in the database:
    /// upcoming flights soonest first, then past flights most recent first.
    /// </summary>
    Task<(IReadOnlyList<Flight> Items, int TotalCount)> GetAdminFlightsPageAsync(
        AdminFlightFilter filter,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException($"{nameof(GetAdminFlightsPageAsync)} is not implemented by this repository.");
}
