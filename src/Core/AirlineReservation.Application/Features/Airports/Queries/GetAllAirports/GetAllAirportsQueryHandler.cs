using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Queries.GetAllAirports;

public class GetAllAirportsQueryHandler : IRequestHandler<GetAllAirportsQuery, ApiResponse<IReadOnlyList<AirportDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public GetAllAirportsQueryHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<IReadOnlyList<AirportDto>>> Handle(GetAllAirportsQuery request, CancellationToken cancellationToken)
    {
        var airports = await _unitOfWork.Airports.FindAsync(a => !a.IsDeleted, cancellationToken);
        var ordered = airports.OrderBy(a => a.City).ThenBy(a => a.Name).ToList();
        var dtos = _mapper.ToDtoList(ordered);

        return ApiResponse<IReadOnlyList<AirportDto>>.SuccessResult(dtos, $"Found {dtos.Count} airport(s).");
    }
}
