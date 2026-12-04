using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Tracking;
using MediatR;

namespace AirlineReservation.Application.Features.Tracking.Queries.GetTrackableFlights;

/// <summary>
/// Same window the tracking page used on the client: airborne, departing within 3 hours,
/// or landed within the last 30 minutes; cancelled flights excluded. The list is capped.
/// </summary>
public sealed class GetTrackableFlightsQueryHandler
    : IRequestHandler<GetTrackableFlightsQuery, ApiResponse<IReadOnlyList<TrackableFlightDto>>>
{
    public static readonly TimeSpan UpcomingWindow = TimeSpan.FromHours(3);
    public static readonly TimeSpan LandedGrace = TimeSpan.FromMinutes(30);
    public const int MaxFlights = 100;

    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public GetTrackableFlightsQueryHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<IReadOnlyList<TrackableFlightDto>>> Handle(
        GetTrackableFlightsQuery request,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var flights = await _unitOfWork.Flights.GetTrackableFlightsAsync(
            departsBeforeUtc: nowUtc + UpcomingWindow,
            arrivesAfterUtc: nowUtc - LandedGrace,
            includeFlightId: request.IncludeFlightId,
            maxCount: MaxFlights,
            cancellationToken);

        return ApiResponse<IReadOnlyList<TrackableFlightDto>>.SuccessResult(flights, $"Found {flights.Count} trackable flight(s).");
    }
}
