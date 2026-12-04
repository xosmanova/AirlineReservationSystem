using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Commands.CancelFlight;

public class CancelFlightCommandHandler : IRequestHandler<CancelFlightCommand, ApiResponse<FlightCancellationResultDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFlightCancellationService _cancellationService;

    public CancelFlightCommandHandler(IUnitOfWork unitOfWork, IFlightCancellationService cancellationService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _cancellationService = cancellationService ?? throw new ArgumentNullException(nameof(cancellationService));
    }

    public async Task<ApiResponse<FlightCancellationResultDto>> Handle(CancelFlightCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.FlightId, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.FlightId} olan uçuş tapılmadı.");
        }

        var outcome = await _cancellationService.CancelAsync(flight, cancellationToken);

        var resultDto = new FlightCancellationResultDto(
            flight.Id,
            flight.FlightNumber,
            outcome.CancelledBookingsCount,
            outcome.TotalRefundedAmount,
            outcome.CancelledAtUtc,
            outcome.RefundFailedCount);

        return ApiResponse<FlightCancellationResultDto>.SuccessResult(resultDto, BuildMessage(flight.FlightNumber, outcome));
    }

    /// <summary>Admin-facing summary; a failed refund is always spelled out, never hidden behind "100%".</summary>
    internal static string BuildMessage(string flightNumber, FlightCancellationOutcome outcome)
    {
        if (outcome.CancelledBookingsCount == 0)
        {
            return $"'{flightNumber}' reysi uğurla ləğv edildi. Aktiv rezervasiya mövcud deyildi.";
        }

        var message = $"'{flightNumber}' reysi ləğv edildi. {outcome.CancelledBookingsCount} aktiv rezervasiya ləğv olundu, geri qaytarılan: {outcome.TotalRefundedAmount:F2} ₼.";

        if (outcome.RefundFailedCount > 0)
        {
            message += $" DİQQƏT: {outcome.RefundFailedCount} rezervasiyanın ödənişi geri qaytarıla bilmədi (RefundFailed), əl ilə yoxlanmalıdır.";
        }

        return message;
    }
}
