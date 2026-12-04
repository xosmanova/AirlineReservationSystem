using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Flights;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Cancels a flight with all of its active bookings (100% refund) in one transaction.
/// Used by both cancellation endpoints so the booking and refund rules cannot diverge.
/// </summary>
public sealed class FlightCancellationService : IFlightCancellationService
{
    private const string Currency = "AZN";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGateway _paymentGateway;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FlightCancellationService> _logger;

    public FlightCancellationService(
        IUnitOfWork unitOfWork,
        IPaymentGateway paymentGateway,
        TimeProvider timeProvider,
        ILogger<FlightCancellationService> logger)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _paymentGateway = paymentGateway ?? throw new ArgumentNullException(nameof(paymentGateway));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<FlightCancellationOutcome> CancelAsync(Flight flight, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(flight);

        // Same transition rules as the status endpoint: Departed, Landed and Cancelled flights cannot be cancelled
        FlightStatusGuard.EnsureCanTransition(flight, FlightStatus.Cancelled);
        var checkedStatus = flight.Status;

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var reversedTransactions = new List<string>();
        int cancelledBookingsCount = 0;
        int refundFailedCount = 0;
        decimal totalRefunded = 0m;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            // Claim the cancellation atomically, only from the status checked above: a parallel cancel
            // or status change updates 0 rows here and stops before any refund is sent
            var claimed = await _unitOfWork.Flights.TryChangeStatusAtomicAsync(
                flight.Id, checkedStatus, FlightStatus.Cancelled, nowUtc, cancellationToken);
            if (claimed == 0)
            {
                throw FlightStatusGuard.ChangedConcurrently(flight);
            }

            flight.Status = FlightStatus.Cancelled;
            flight.UpdatedAt = nowUtc;

            var activeBookings = await _unitOfWork.Bookings.GetActiveBookingsByFlightIdAsync(flight.Id, cancellationToken);

            // From here on refunds leave the system: the caller's token must not stop the loop halfway
            foreach (var booking in activeBookings)
            {
                // Same conditional update as a customer cancellation: if the customer cancelled this
                // booking meanwhile (and got their tiered refund), it is skipped instead of refunded again
                var bookingClaimed = await _unitOfWork.Bookings.CancelBookingAtomicAsync(
                    booking.Id, booking.TotalAmount, nowUtc, CancellationToken.None);
                if (bookingClaimed == 0)
                {
                    continue;
                }

                booking.Status = BookingStatus.Cancelled;
                booking.RefundAmount = booking.TotalAmount; // 100%: the airline cancelled the flight
                booking.CancelledAtUtc = nowUtc;

                foreach (var ticket in booking.Tickets.Where(t => t.FlightId == flight.Id))
                {
                    ticket.IsCancelled = true;
                    ticket.CancelledAtUtc = nowUtc;
                }

                cancelledBookingsCount++;

                if (booking.Payment is null)
                {
                    // Nothing was charged through the gateway, so there is nothing to reverse
                    totalRefunded += booking.TotalAmount;
                    continue;
                }

                if (await TryReverseAsync(booking, booking.Payment))
                {
                    booking.Payment.Status = PaymentStatus.Refunded;
                    totalRefunded += booking.TotalAmount;
                    if (!string.IsNullOrWhiteSpace(booking.Payment.TransactionReference))
                    {
                        reversedTransactions.Add(booking.Payment.TransactionReference);
                    }
                }
                else
                {
                    booking.Payment.Status = PaymentStatus.RefundFailed;
                    refundFailedCount++;
                }
            }

            await _unitOfWork.CommitTransactionAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);

            if (reversedTransactions.Count > 0)
            {
                // Money already went back to the customers but the database kept the bookings active
                _logger.LogCritical(
                    ex,
                    "CRITICAL: Flight {FlightId} cancellation was rolled back after refunds were sent for transactions {TransactionReferences}. Manual reconciliation required.",
                    flight.Id,
                    string.Join(", ", reversedTransactions));
            }

            throw;
        }

        if (refundFailedCount > 0)
        {
            _logger.LogWarning(
                "Flight {FlightId} cancelled; {RefundFailedCount} of {CancelledBookingsCount} refunds failed and were marked RefundFailed.",
                flight.Id,
                refundFailedCount,
                cancelledBookingsCount);
        }

        return new FlightCancellationOutcome(cancelledBookingsCount, refundFailedCount, totalRefunded, nowUtc);
    }

    /// <summary>
    /// Reverses the booking's payment. Returns false (never throws) when the reversal is impossible,
    /// rejected or fails, so one bad payment does not block the other passengers' refunds.
    /// </summary>
    private async Task<bool> TryReverseAsync(Booking booking, Payment payment)
    {
        if (booking.TotalAmount <= 0m)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(payment.TransactionReference))
        {
            _logger.LogError(
                "Refund for booking {BookingId} is impossible: the payment has no transaction reference.",
                booking.Id);
            return false;
        }

        try
        {
            var result = await _paymentGateway.ReverseAsync(
                new PaymentReversalRequest(payment.TransactionReference, booking.TotalAmount, Currency),
                CancellationToken.None);

            if (!result.Success)
            {
                _logger.LogError(
                    "Refund for booking {BookingId} (transaction {TransactionReference}) was rejected: {Error}",
                    booking.Id,
                    payment.TransactionReference,
                    result.ErrorMessage);
            }

            return result.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Refund call for booking {BookingId} (transaction {TransactionReference}) failed.",
                booking.Id,
                payment.TransactionReference);
            return false;
        }
    }
}
