using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airline;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Queries.GetAirlineById;

public class GetAirlineByIdQueryHandler : IRequestHandler<GetAirlineByIdQuery, ApiResponse<AirlineDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public GetAirlineByIdQueryHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirlineDto>> Handle(GetAirlineByIdQuery request, CancellationToken cancellationToken)
    {
        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.Id, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"Airline with ID {request.Id} was not found.");
        }

        var dto = _mapper.ToDto(airline);
        return ApiResponse<AirlineDto>.SuccessResult(dto, "Airline retrieved successfully.");
    }
}
