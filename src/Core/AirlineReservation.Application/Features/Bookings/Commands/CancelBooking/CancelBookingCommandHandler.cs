using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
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
        TimeProvider? timeProvider = null,
        IPaymentGateway? paymentGateway = null,
        ILogger<CancelBookingCommandHandler>? logger = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _cancellationPolicyService = cancellationPolicyService ?? throw new ArgumentNullException(nameof(cancellationPolicyService));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _paymentGateway = paymentGateway ?? new StubPaymentGateway();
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

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            // If a refund is due and payment reference exists, invoke payment reversal on the gateway
            if (calculation.RefundAmount > 0 && booking.Payment != null && !string.IsNullOrWhiteSpace(booking.Payment.TransactionReference))
            {
                try
                {
                    var reversalResult = await _paymentGateway.ReverseAsync(
                        new PaymentReversalRequest(booking.Payment.TransactionReference, calculation.RefundAmount, "AZN"),
                        cancellationToken);

                    if (!reversalResult.Success)
                    {
                        _logger?.LogWarning("Payment reversal for booking {BookingId} was not successful: {Error}", booking.Id, reversalResult.ErrorMessage);
                    }
                }
                catch (Exception revEx)
                {
                    _logger?.LogError(revEx, "Payment reversal call failed for booking {BookingId} and transaction {TransactionReference}.", booking.Id, booking.Payment.TransactionReference);
                }
            }
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var detailsDto = booking.ToDetailsDto();
        return ApiResponse<BookingDetailsDto>.SuccessResult(detailsDto, "Booking cancelled successfully.");
    }
}
