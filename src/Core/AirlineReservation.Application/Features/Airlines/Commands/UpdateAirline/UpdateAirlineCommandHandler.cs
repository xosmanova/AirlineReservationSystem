using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airline;
using MediatR;

namespace AirlineReservation.Application.Features.Airlines.Commands.UpdateAirline;

public class UpdateAirlineCommandHandler : IRequestHandler<UpdateAirlineCommand, ApiResponse<AirlineDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public UpdateAirlineCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirlineDto>> Handle(UpdateAirlineCommand request, CancellationToken cancellationToken)
    {
        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.Id, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan aviaşirkət tapılmadı.");
        }

        airline.Name = request.Name.Trim();
        airline.LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
        airline.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Airlines.Update(airline);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(airline);
        return ApiResponse<AirlineDto>.SuccessResult(dto, "Aviaşirkət məlumatları uğurla yeniləndi.");
    }
}
