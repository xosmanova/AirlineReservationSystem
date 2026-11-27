using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airport;
using MediatR;

namespace AirlineReservation.Application.Features.Airports.Commands.UpdateAirport;

public class UpdateAirportCommandHandler : IRequestHandler<UpdateAirportCommand, ApiResponse<AirportDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AirlineMappingProfile _mapper;

    public UpdateAirportCommandHandler(IUnitOfWork unitOfWork, AirlineMappingProfile mapper)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public async Task<ApiResponse<AirportDto>> Handle(UpdateAirportCommand request, CancellationToken cancellationToken)
    {
        var airport = await _unitOfWork.Airports.GetByIdAsync(request.Id, cancellationToken);
        if (airport == null || airport.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan hava limanı tapılmadı.");
        }

        airport.Name = request.Name.Trim();
        airport.City = request.City.Trim();
        airport.Country = request.Country.Trim();
        airport.TimeZone = request.TimeZone.Trim();
        airport.Aliases = string.IsNullOrWhiteSpace(request.Aliases) ? null : request.Aliases.Trim();
        airport.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Airports.Update(airport);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = _mapper.ToDto(airport);
        return ApiResponse<AirportDto>.SuccessResult(dto, "Hava limanı məlumatları uğurla yeniləndi.");
    }
}
