using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Tracking;
using MediatR;

namespace AirlineReservation.Application.Features.Tracking.Queries.GetFlightTracking;

/// <summary>
/// Handles real-time flight telemetry queries using spherical trigonometry and domain tracking service.
/// </summary>
public class GetFlightTrackingQueryHandler : IRequestHandler<GetFlightTrackingQuery, ApiResponse<FlightTrackingDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITrackingService _trackingService;
    private readonly TimeProvider _timeProvider;

    public GetFlightTrackingQueryHandler(
        IUnitOfWork unitOfWork,
        ITrackingService trackingService,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _trackingService = trackingService ?? throw new ArgumentNullException(nameof(trackingService));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<FlightTrackingDto>> Handle(GetFlightTrackingQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.FlightId, cancellationToken);
        if (flight == null)
        {
            throw new NotFoundException($"ID-si {request.FlightId} olan uçuş tapılmadı.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var telemetry = _trackingService.CalculateTelemetry(flight, nowUtc);

        return ApiResponse<FlightTrackingDto>.SuccessResult(telemetry, "Uçuşun canlı telemetriya məlumatları uğurla əldə edildi.");
    }
}
