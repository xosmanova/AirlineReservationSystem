using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Contracts.Persistence;

/// <summary>
/// Booking-specific repository contract for PNR lookups and user itinerary queries.
/// </summary>
public interface IBookingRepository : IGenericRepository<Booking>
{
    Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default);

    Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default);

    Task<int> CancelBookingAtomicAsync(int bookingId, decimal refundAmount, DateTime cancelledAtUtc, CancellationToken cancellationToken = default)
        => Task.FromResult(1);

    Task<IReadOnlyList<Booking>> GetActiveBookingsByFlightIdAsync(int flightId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Booking>>([]);

    Task<PagedResult<Booking>> GetAdminBookingsAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new PagedResult<Booking>());

    Task<DashboardStatsDto> GetDashboardStatsAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
        => Task.FromResult(new DashboardStatsDto());

    Task<ActivePassportFlightConflict?> FindConflictingActiveTicketAsync(
        int targetFlightId,
        IReadOnlyCollection<string> normalizedPassports,
        DateTime windowStartUtc,
        DateTime windowEndUtc,
        CancellationToken cancellationToken = default)
        => Task.FromResult<ActivePassportFlightConflict?>(null);
}

/// <summary>
/// Lean projection returned when a passenger passport already holds an active ticket
/// on the same flight or an overlapping flight time window.
/// </summary>
public sealed record ActivePassportFlightConflict(
    string NormalizedPassportNumber,
    string FlightNumber,
    DateTime DepartureTimeUtc);
