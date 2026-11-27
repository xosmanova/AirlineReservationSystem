using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetFlightRoutes;

public class GetFlightRoutesQueryHandler : IRequestHandler<GetFlightRoutesQuery, ApiResponse<IReadOnlyList<FlightRouteSummaryDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFlightRoutesQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<FlightRouteSummaryDto>>> Handle(GetFlightRoutesQuery request, CancellationToken cancellationToken)
    {
        var routes = await _unitOfWork.Flights.GetFlightRoutesSummaryAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<FlightRouteSummaryDto>>.SuccessResult(routes, "Aktiv marşrutlar icmalı uğurla əldə edildi.");
    }
}
