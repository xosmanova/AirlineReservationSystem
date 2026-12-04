using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetAdminFlights;

public sealed class GetAdminFlightsQueryHandler : IRequestHandler<GetAdminFlightsQuery, ApiResponse<PagedResult<FlightDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;
    private readonly TimeProvider _timeProvider;

    public GetAdminFlightsQueryHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<PagedResult<FlightDto>>> Handle(GetAdminFlightsQuery request, CancellationToken cancellationToken)
    {
        var filter = new AdminFlightFilter(
            request.Search,
            request.Origin,
            request.Destination,
            request.Status,
            request.Page,
            request.PageSize);

        var (flights, totalCount) = await _unitOfWork.Flights.GetAdminFlightsPageAsync(
            filter,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);

        var items = flights
            .Select(f =>
            {
                var dto = _mapper.ToDto(f);
                dto.TotalSeats = f.Aircraft?.TotalSeats ?? 0;
                dto.AircraftModel = f.Aircraft?.Model ?? string.Empty;
                return dto;
            })
            .ToList();

        return ApiResponse<PagedResult<FlightDto>>.SuccessResult(
            new PagedResult<FlightDto>(items, totalCount, request.Page, request.PageSize),
            $"Found {totalCount} flight(s).");
    }
}
