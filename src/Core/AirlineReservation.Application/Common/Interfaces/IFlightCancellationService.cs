using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Interfaces;

/// <summary>
/// Single implementation of flight cancellation, shared by POST /flights/{id}/cancel and
/// POST|PATCH /flights/{id}/status (Cancelled).
/// </summary>
public interface IFlightCancellationService
{
    /// <summary>
    /// Cancels the (tracked) flight and every active booking on it in one transaction:
    /// bookings become Cancelled with a 100% refund amount, tickets are cancelled (seats freed),
    /// and each payment is reversed through the gateway with <see cref="CancellationToken.None"/>.
    /// A reversal that fails or throws marks the payment <c>RefundFailed</c> instead of <c>Refunded</c>.
    /// Throws ConflictException when the status rules forbid cancelling (Departed, Landed, Cancelled)
    /// or when the status was changed by a concurrent request.
    /// </summary>
    Task<FlightCancellationOutcome> CancelAsync(Flight flight, CancellationToken cancellationToken = default);
}

/// <param name="CancelledBookingsCount">Bookings cancelled by this call.</param>
/// <param name="RefundFailedCount">Bookings whose payment reversal failed (payment marked RefundFailed).</param>
/// <param name="TotalRefundedAmount">Amount actually refunded (failed reversals excluded).</param>
/// <param name="CancelledAtUtc">Cancellation timestamp from the injected TimeProvider.</param>
public sealed record FlightCancellationOutcome(
    int CancelledBookingsCount,
    int RefundFailedCount,
    decimal TotalRefundedAmount,
    DateTime CancelledAtUtc);
