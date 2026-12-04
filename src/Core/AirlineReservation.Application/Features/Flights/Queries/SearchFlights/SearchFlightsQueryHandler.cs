using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.SearchFlights;

/// <summary>
/// CQRS Query Handler for flight search.
/// Executes optimized SQL search with timezone-aware boundaries, sellable statuses,
/// SQL-level seat availability filtering, and paginated projection.
/// </summary>
public class SearchFlightsQueryHandler : IRequestHandler<SearchFlightsQuery, ApiResponse<PagedResult<FlightDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBusinessTime _businessTime;
    private readonly IPricingService _pricingService;
    private readonly TimeProvider _timeProvider;

    public SearchFlightsQueryHandler(
        IUnitOfWork unitOfWork,
        IBusinessTime businessTime,
        IPricingService pricingService,
        TimeProvider? timeProvider = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _businessTime = businessTime ?? throw new ArgumentNullException(nameof(businessTime));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<ApiResponse<PagedResult<FlightDto>>> Handle(SearchFlightsQuery request, CancellationToken cancellationToken)
    {
        var startUtc = _businessTime.StartOfLocalDayUtc(request.DepartureDate);
        var endUtc = _businessTime.EndOfLocalDayUtc(request.DepartureDate);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        int requiredPassengers = request.PassengersCount.GetValueOrDefault(1);
        if (requiredPassengers <= 0) requiredPassengers = 1;

        var candidates = await _unitOfWork.Flights.SearchFlightsAsync(
            request.DepartureAirportId,
            request.ArrivalAirportId,
            startUtc,
            endUtc,
            nowUtc,
            requiredPassengers,
            request.AirlineId,
            request.MaxStops,
            cancellationToken);

        // "From" price shown on result cards: the same pricing engine the seat map uses,
        // for the cheapest seat type (standard economy, no position fee)
        foreach (var flight in candidates)
        {
            flight.StartingPrice = _pricingService.CalculateSeatPrice(new SeatPricingInput(
                FlightBasePrice: flight.BasePrice,
                SeatMultiplier: 1.0m,
                IsWindow: false,
                IsAisle: false,
                DepartureTimeUtc: flight.DepartureTimeUtc)).FinalPrice;
        }

        // Price filter on the price the user actually sees (last-minute demand included)
        IEnumerable<FlightDto> filtered = candidates;
        if (request.MinPrice.HasValue && request.MinPrice.Value >= 0)
        {
            filtered = filtered.Where(f => f.StartingPrice >= request.MinPrice.Value);
        }
        if (request.MaxPrice.HasValue && request.MaxPrice.Value > 0)
        {
            filtered = filtered.Where(f => f.StartingPrice <= request.MaxPrice.Value);
        }

        var sorted = SortFlights(filtered, request.SortBy, request.SortDirection).ToList();
        int totalCount = sorted.Count;

        // Paging after filtering, so TotalCount and pages match the visible prices
        IReadOnlyList<FlightDto> items = request.Page > 0 && request.PageSize > 0
            ? sorted.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToList()
            : sorted;

        var pagedResult = new PagedResult<FlightDto>(items, totalCount, request.Page, request.PageSize);

        string message = totalCount > 0
            ? $"Found {totalCount} flight(s) matching your criteria."
            : "No flights found matching the specified search criteria.";

        return ApiResponse<PagedResult<FlightDto>>.SuccessResult(pagedResult, message);
    }

    /// <summary>
    /// Sorts by starting price, duration or departure time (default); ties broken by Id for stable paging.
    /// </summary>
    private static IOrderedEnumerable<FlightDto> SortFlights(IEnumerable<FlightDto> flights, string? sortBy, string? sortDirection)
    {
        bool isDescending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        Func<FlightDto, object?> key = sortBy?.ToLowerInvariant() switch
        {
            "price" => f => f.StartingPrice,
            "duration" => f => f.DurationMinutes,
            _ => f => f.DepartureTimeUtc
        };

        var ordered = isDescending ? flights.OrderByDescending(key) : flights.OrderBy(key);
        return ordered.ThenBy(f => f.Id);
    }
}
