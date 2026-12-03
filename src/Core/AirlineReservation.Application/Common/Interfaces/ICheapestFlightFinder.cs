using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Interfaces;

/// <summary>
/// Finds the upcoming flight with the lowest starting price (standard economy seat, priced by PricingService).
/// </summary>
public interface ICheapestFlightFinder
{
    /// <summary>
    /// Returns the cheapest scheduled flight with at least one free seat departing after <paramref name="nowUtc"/>
    /// and no later than <paramref name="untilUtc"/>, optionally limited to the given airports.
    /// Flight is null when no such flight exists.
    /// </summary>
    Task<(Flight? Flight, decimal StartingPrice)> FindAsync(
        DateTime nowUtc,
        DateTime untilUtc,
        IReadOnlyCollection<int>? departureAirportIds,
        IReadOnlyCollection<int>? arrivalAirportIds,
        CancellationToken cancellationToken = default);
}
