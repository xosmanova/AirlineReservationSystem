using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Application.Features.Bookings.Commands.CancelBooking;

/// <summary>
/// Command handler that executes booking cancellation, updates ticket status, marks payments as refunded,
/// and applies policy-driven refunds within an ACID transaction.
/// </summary>
public class CancelBookingCommandHandler : IRequestHandler<CancelBookingCommand, ApiResponse<BookingDetailsDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICancellationPolicyService _cancellationPolicyService;
    private readonly IPaymentGateway _paymentGateway;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CancelBookingCommandHandler>? _logger;

    public CancelBookingCommandHandler(
        IUnitOfWork unitOfWork,
        ICancellationPolicyService cancellationPolicyService,
        TimeProvider timeProvider,
        IPaymentGateway paymentGateway,
        ILogger<CancelBookingCommandHandler>? logger = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _cancellationPolicyService = cancellationPolicyService ?? throw new ArgumentNullException(nameof(cancellationPolicyService));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        // No silent fallback: a missing gateway must fail at startup, not pretend refunds succeeded
        _paymentGateway = paymentGateway ?? throw new ArgumentNullException(nameof(paymentGateway));
        _logger = logger;
    }

    public async Task<ApiResponse<BookingDetailsDto>> Handle(
        CancelBookingCommand request,
        CancellationToken cancellationToken)
    {
        var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(request.BookingId, trackChanges: true, cancellationToken);
        if (booking == null)
        {
            throw new NotFoundException($"Booking with ID {request.BookingId} was not found.");
        }

        // Ownership verification: non-admin users can only cancel their own bookings
        if (!request.IsAdmin && booking.UserId != request.UserId)
        {
            throw new ForbiddenException("You do not have permission to cancel this booking.");
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            throw new ConflictException("Booking is already cancelled.");
        }

        var flight = booking.Tickets.FirstOrDefault()?.Flight;
        if (flight == null)
        {
            throw new BadRequestException("Cannot determine flight details for this booking.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var calculation = _cancellationPolicyService.CalculateRefund(booking.TotalAmount, flight.DepartureTimeUtc, nowUtc);

        if (!calculation.CanCancel)
        {
            throw new BadRequestException(calculation.Reason ?? "Booking cannot be cancelled.");
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var affected = await _unitOfWork.Bookings.CancelBookingAtomicAsync(
                booking.Id,
                calculation.RefundAmount,
                nowUtc,
                cancellationToken);

            if (affected == 0)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException("Booking is already cancelled.");
            }

            booking.Status = BookingStatus.Cancelled;
            booking.RefundAmount = calculation.RefundAmount;
            booking.CancelledAtUtc = nowUtc;

            foreach (var ticket in booking.Tickets)
            {
                ticket.IsCancelled = true;
                ticket.CancelledAtUtc = nowUtc;
            }

            if (booking.Payment != null)
            {
                booking.Payment.Status = PaymentStatus.Refunded;
            }

            // Step: Invoke payment reversal on the gateway BEFORE committing the transaction.
            // If the gateway fails (issuer timeout, communication failure, decline), roll back the database transaction
            // so the booking remains Confirmed, tickets stay active, and the user can safely retry cancellation.
            if (calculation.RefundAmount > 0 && booking.Payment != null && !string.IsNullOrWhiteSpace(booking.Payment.TransactionReference))
            {
                PaymentReversalResult reversalResult;
                try
                {
                    reversalResult = await _paymentGateway.ReverseAsync(
                        new PaymentReversalRequest(booking.Payment.TransactionReference, calculation.RefundAmount, "AZN"),
                        cancellationToken);
                }
                catch (Exception revEx)
                {
                    await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                    _logger?.LogError(revEx, "Payment reversal call failed for booking {BookingId} and transaction {TransactionReference}.", booking.Id, booking.Payment.TransactionReference);
                    throw new BadGatewayException("Failed to process payment refund with payment processor. Booking remains confirmed; please retry cancellation.", revEx);
                }

                if (!reversalResult.Success)
                {
                    await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                    _logger?.LogWarning("Payment reversal for booking {BookingId} was rejected by processor: {Error}", booking.Id, reversalResult.ErrorMessage);
                    throw new BadGatewayException($"Payment reversal rejected by issuer: {reversalResult.ErrorMessage ?? "Unknown failure"}. Booking remains confirmed; please retry cancellation.");
                }
            }

            try
            {
                await _unitOfWork.SaveChangesAsync(CancellationToken.None);
                await _unitOfWork.CommitTransactionAsync(CancellationToken.None);
            }
            catch (Exception commitEx)
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                _logger?.LogCritical(commitEx, "CRITICAL: Payment reversal succeeded for transaction {TransactionReference} (Amount: {Amount}), but database commit failed for booking {BookingId}. Manual reconciliation required.", booking.Payment?.TransactionReference, calculation.RefundAmount, booking.Id);
                throw;
            }
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }

        var detailsDto = booking.ToDetailsDto();
        return ApiResponse<BookingDetailsDto>.SuccessResult(detailsDto, "Booking cancelled successfully.");
    }
}
