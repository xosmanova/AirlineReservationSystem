using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Finds the flight with the lowest starting price (PricingService, standard economy seat) without
/// loading every upcoming flight. Candidates arrive in BasePrice order, in small batches.
/// PricingService never prices a standard economy seat below its BasePrice (no position fee, and
/// PricingSettings rejects a demand multiplier below 1.0), so once a candidate's BasePrice reaches
/// the best starting price found so far, no later candidate can be cheaper and the search stops.
/// </summary>
public class CheapestFlightFinder : ICheapestFlightFinder
{
    /// <summary>How far ahead upcoming flights are searched (days).</summary>
    public const int UpcomingSearchWindowDays = 30;

    private const int CandidateBatchSize = 10;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingService _pricingService;

    public CheapestFlightFinder(IUnitOfWork unitOfWork, IPricingService pricingService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
    }

    public async Task<(Flight? Flight, decimal StartingPrice)> FindAsync(
        DateTime nowUtc,
        DateTime untilUtc,
        IReadOnlyCollection<int>? departureAirportIds,
        IReadOnlyCollection<int>? arrivalAirportIds,
        CancellationToken cancellationToken = default)
    {
        Flight? best = null;
        decimal bestPrice = 0m;
        int skip = 0;

        while (true)
        {
            var batch = await _unitOfWork.Flights.GetUpcomingFlightsByBasePriceAsync(
                nowUtc,
                untilUtc,
                skip,
                CandidateBatchSize,
                departureAirportIds,
                arrivalAirportIds,
                cancellationToken);

            foreach (var flight in batch)
            {
                if (best is not null && flight.BasePrice >= bestPrice)
                {
                    return (best, bestPrice);
                }

                var price = _pricingService.CalculateSeatPrice(new SeatPricingInput(
                    FlightBasePrice: flight.BasePrice,
                    SeatMultiplier: 1.0m,
                    IsWindow: false,
                    IsAisle: false,
                    DepartureTimeUtc: flight.DepartureTimeUtc)).FinalPrice;

                // Strictly lower only: on equal prices the earlier candidate (earlier departure) wins
                if (best is null || price < bestPrice)
                {
                    best = flight;
                    bestPrice = price;
                }
            }

            if (batch.Count < CandidateBatchSize)
            {
                return (best, bestPrice);
            }

            skip += CandidateBatchSize;
        }
    }
}
