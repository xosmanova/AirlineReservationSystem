using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetRouteStartingPrices;

/// <summary>
/// For each requested destination, finds the cheapest upcoming flight with the shared
/// <see cref="ICheapestFlightFinder"/> (same search the assistant uses). Destinations without
/// an upcoming flight, and unknown airport codes, are left out of the result.
/// </summary>
public class GetRouteStartingPricesQueryHandler
    : IRequestHandler<GetRouteStartingPricesQuery, ApiResponse<IReadOnlyList<RouteStartingPriceDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICheapestFlightFinder _cheapestFlightFinder;
    private readonly IBusinessTime _businessTime;
    private readonly TimeProvider _timeProvider;

    public GetRouteStartingPricesQueryHandler(
        IUnitOfWork unitOfWork,
        ICheapestFlightFinder cheapestFlightFinder,
        IBusinessTime businessTime,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _cheapestFlightFinder = cheapestFlightFinder ?? throw new ArgumentNullException(nameof(cheapestFlightFinder));
        _businessTime = businessTime ?? throw new ArgumentNullException(nameof(businessTime));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<IReadOnlyList<RouteStartingPriceDto>>> Handle(
        GetRouteStartingPricesQuery request,
        CancellationToken cancellationToken)
    {
        var fromCode = request.From.Trim().ToUpperInvariant();
        var toCodes = request.ArrivalCodes;

        var airports = await _unitOfWork.Airports.FindAsync(
            a => a.IataCode == fromCode || toCodes.Contains(a.IataCode),
            cancellationToken);

        var departure = airports.FirstOrDefault(a => a.IataCode == fromCode);
        var results = new List<RouteStartingPriceDto>();

        if (departure is not null)
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var untilUtc = nowUtc.AddDays(CheapestFlightFinder.UpcomingSearchWindowDays);

            foreach (var toCode in toCodes)
            {
                var arrival = airports.FirstOrDefault(a => a.IataCode == toCode);
                if (arrival is null || arrival.Id == departure.Id)
                {
                    continue;
                }

                var (flight, startingPrice) = await _cheapestFlightFinder.FindAsync(
                    nowUtc,
                    untilUtc,
                    [departure.Id],
                    [arrival.Id],
                    cancellationToken);

                if (flight is null)
                {
                    continue;
                }

                results.Add(new RouteStartingPriceDto(
                    DepartureAirportIata: departure.IataCode,
                    ArrivalAirportIata: arrival.IataCode,
                    FlightId: flight.Id,
                    DepartureDateLocal: DateOnly.FromDateTime(_businessTime.ToLocal(flight.DepartureTimeUtc)),
                    StartingPrice: startingPrice,
                    DurationMinutes: (int)Math.Round(flight.Duration.TotalMinutes),
                    Stops: flight.Stops));
            }
        }

        return ApiResponse<IReadOnlyList<RouteStartingPriceDto>>.SuccessResult(
            results,
            "Route starting prices retrieved successfully.");
    }
}
