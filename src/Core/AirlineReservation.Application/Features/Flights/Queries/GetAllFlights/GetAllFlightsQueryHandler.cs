using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using MediatR;

namespace AirlineReservation.Application.Features.Flights.Queries.GetAllFlights;

public class GetAllFlightsQueryHandler : IRequestHandler<GetAllFlightsQuery, ApiResponse<IReadOnlyList<FlightDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public GetAllFlightsQueryHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<IReadOnlyList<FlightDto>>> Handle(GetAllFlightsQuery request, CancellationToken cancellationToken)
    {
        var flights = await _unitOfWork.Flights.GetAllWithDetailsAsync(cancellationToken);

        var dtos = flights
            .OrderByDescending(f => f.DepartureTimeUtc)
            .Select(f =>
            {
                var dto = _mapper.ToDto(f);
                dto.TotalSeats = f.Aircraft?.TotalSeats ?? 0;
                dto.AircraftModel = f.Aircraft?.Model ?? string.Empty;
                return dto;
            })
            .ToList();

        return ApiResponse<IReadOnlyList<FlightDto>>.SuccessResult(dtos, $"Found {dtos.Count} flight(s).");
    }
}
