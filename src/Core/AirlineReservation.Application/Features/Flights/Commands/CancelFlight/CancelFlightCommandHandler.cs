using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Application.Features.Flights.Commands.CancelFlight;

public class CancelFlightCommandHandler : IRequestHandler<CancelFlightCommand, ApiResponse<FlightCancellationResultDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGateway _paymentGateway;
    private readonly ILogger<CancelFlightCommandHandler>? _logger;

    public CancelFlightCommandHandler(
        IUnitOfWork unitOfWork,
        IPaymentGateway? paymentGateway = null,
        ILogger<CancelFlightCommandHandler>? logger = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _paymentGateway = paymentGateway ?? new StubPaymentGateway();
        _logger = logger;
    }

    public async Task<ApiResponse<FlightCancellationResultDto>> Handle(CancelFlightCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.FlightId, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.FlightId} olan uçuş tapılmadı.");
        }

        if (flight.Status == FlightStatus.Cancelled)
        {
            throw new ConflictException($"'{flight.FlightNumber}' nömrəli reys artıq ləğv edilib.");
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var nowUtc = DateTime.UtcNow;
            flight.Status = FlightStatus.Cancelled;
            flight.UpdatedAt = nowUtc;
            _unitOfWork.Flights.Update(flight);

            var activeBookings = await _unitOfWork.Bookings.GetActiveBookingsByFlightIdAsync(flight.Id, cancellationToken);
            int cancelledBookingsCount = 0;
            decimal totalRefunded = 0m;

            foreach (var booking in activeBookings)
            {
                booking.Status = BookingStatus.Cancelled;
                booking.RefundAmount = booking.TotalAmount; // 100% refund as per PLAN.md
                booking.CancelledAtUtc = nowUtc;
                totalRefunded += booking.TotalAmount;
                cancelledBookingsCount++;

                foreach (var ticket in booking.Tickets.Where(t => t.FlightId == flight.Id))
                {
                    ticket.IsCancelled = true;
                    ticket.CancelledAtUtc = nowUtc;
                }

                if (booking.Payment != null)
                {
                    booking.Payment.Status = PaymentStatus.Refunded;

                    if (!string.IsNullOrWhiteSpace(booking.Payment.TransactionReference))
                    {
                        try
                        {
                            await _paymentGateway.ReverseAsync(
                                new PaymentReversalRequest(booking.Payment.TransactionReference, booking.TotalAmount, "AZN"),
                                cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogWarning(ex, "Payment reversal call failed for booking {BookingId} and transaction {TransactionReference}", booking.Id, booking.Payment.TransactionReference);
                        }
                    }
                }

                _unitOfWork.Bookings.Update(booking);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            var resultDto = new FlightCancellationResultDto(
                flight.Id,
                flight.FlightNumber,
                cancelledBookingsCount,
                totalRefunded,
                nowUtc
            );

            var message = cancelledBookingsCount > 0
                ? $"'{flight.FlightNumber}' reysi uğurla ləğv edildi. {cancelledBookingsCount} aktiv rezervasiya 100% geri qaytarılma ilə ləğv olundu (Cəmi: {totalRefunded:F2} ₼)."
                : $"'{flight.FlightNumber}' reysi uğurla ləğv edildi. Aktiv rezervasiya mövcud deyildi.";

            return ApiResponse<FlightCancellationResultDto>.SuccessResult(resultDto, message);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}
