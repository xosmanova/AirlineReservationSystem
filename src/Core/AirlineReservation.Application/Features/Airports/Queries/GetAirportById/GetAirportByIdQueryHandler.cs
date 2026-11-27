using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Queries.GetAirportById;

public class GetAirportByIdQueryHandler : IRequestHandler<GetAirportByIdQuery, ApiResponse<AirportDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public GetAirportByIdQueryHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirportDto>> Handle(GetAirportByIdQuery request, CancellationToken cancellationToken)
    {
        var airport = await _unitOfWork.Airports.GetByIdAsync(request.Id, cancellationToken);
        if (airport == null || airport.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan hava limanı tapılmadı.");
        }

        var dto = _mapper.ToDto(airport);
        return ApiResponse<AirportDto>.SuccessResult(dto, "Hava limanı məlumatları uğurla gətirildi.");
    }
}
