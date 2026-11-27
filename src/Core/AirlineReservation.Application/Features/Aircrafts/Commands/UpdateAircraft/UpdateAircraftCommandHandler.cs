using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraft;

public class UpdateAircraftCommandHandler : IRequestHandler<UpdateAircraftCommand, ApiResponse<AircraftDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAircraftCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<AircraftDto>> Handle(UpdateAircraftCommand request, CancellationToken cancellationToken)
    {
        var aircraft = await _unitOfWork.Aircrafts.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.Id} olan təyyarə tapılmadı.");
        }

        var airline = await _unitOfWork.Airlines.GetByIdAsync(request.AirlineId, cancellationToken);
        if (airline == null || airline.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AirlineId} olan aviaşirkət tapılmadı.");
        }

        var normalizedTail = request.TailNumber.Trim().ToUpperInvariant();
        var tailExists = await _unitOfWork.Aircrafts.AnyAsync(
            a => a.TailNumber == normalizedTail && a.Id != request.Id && !a.IsDeleted,
            cancellationToken);

        if (tailExists)
        {
            throw new ConflictException($"'{normalizedTail}' qeydiyyat nömrəli başqa təyyarə artıq mövcuddur.");
        }

        aircraft.Model = request.Model.Trim();
        aircraft.TailNumber = normalizedTail;
        aircraft.AirlineId = request.AirlineId;
        aircraft.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Aircrafts.Update(aircraft);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new AircraftDto
        {
            Id = aircraft.Id,
            Model = aircraft.Model,
            TailNumber = aircraft.TailNumber,
            TotalSeats = aircraft.TotalSeats,
            AirlineId = aircraft.AirlineId,
            AirlineName = airline.Name,
            AirlineCode = airline.Code
        };

        return ApiResponse<AircraftDto>.SuccessResult(dto, "Təyyarə məlumatları uğurla yeniləndi.");
    }
}
