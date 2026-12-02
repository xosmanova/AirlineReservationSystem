using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetFlightCateringReport;

/// <summary>
/// Aggregates active ticket meal and baggage selections for a flight in fixed order
/// and computes extra meal revenue using shared checkout pricing constants.
/// </summary>
public class GetFlightCateringReportQueryHandler
    : IRequestHandler<GetFlightCateringReportQuery, ApiResponse<FlightCateringReportDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFlightCateringReportQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<FlightCateringReportDto>> Handle(
        GetFlightCateringReportQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var summary = await _unitOfWork.Flights.GetFlightCateringSummaryAsync(request.FlightId, cancellationToken);
        if (summary is null)
        {
            throw new NotFoundException($"ID-si {request.FlightId} olan reys tapılmadı.");
        }

        var mealCountsByOption = AggregateCounts(summary.MealCounts, AncillaryPricing.StandardOption);
        var baggageCountsByOption = AggregateCounts(summary.BaggageCounts, AncillaryPricing.StandardOption);

        var meals = new List<MealCateringItemDto>(AncillaryPricing.OrderedMealOptions.Length);
        foreach (var option in AncillaryPricing.OrderedMealOptions)
        {
            mealCountsByOption.TryGetValue(option, out int count);
            decimal unitPrice = AncillaryPricing.GetMealFee(option);
            decimal revenue = count * unitPrice;
            meals.Add(new MealCateringItemDto(option, count, unitPrice, revenue));
        }

        var baggage = new List<BaggageSummaryItemDto>(AncillaryPricing.OrderedBaggageOptions.Length);
        foreach (var option in AncillaryPricing.OrderedBaggageOptions)
        {
            baggageCountsByOption.TryGetValue(option, out int count);
            baggage.Add(new BaggageSummaryItemDto(option, count));
        }

        int totalActivePassengers = summary.MealCounts.Sum(m => m.Count);
        decimal extraMealRevenue = meals.Sum(m => m.Revenue);

        var report = new FlightCateringReportDto
        {
            FlightId = summary.FlightId,
            FlightNumber = summary.FlightNumber,
            TotalActivePassengers = totalActivePassengers,
            ExtraMealRevenue = extraMealRevenue,
            Meals = meals,
            Baggage = baggage
        };

        return ApiResponse<FlightCateringReportDto>.SuccessResult(report, "Reys üzrə yemək hesabatı uğurla hazırlandı.");
    }

    private static Dictionary<string, int> AggregateCounts(IReadOnlyList<FlightOptionCount> rows, string fallbackOption)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            var key = string.IsNullOrWhiteSpace(row.Option) ? fallbackOption : row.Option.Trim();
            map[key] = map.GetValueOrDefault(key) + row.Count;
        }
        return map;
    }
}
