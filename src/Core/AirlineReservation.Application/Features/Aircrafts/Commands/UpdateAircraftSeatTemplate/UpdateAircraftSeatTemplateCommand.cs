using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftSeatTemplate;

public sealed record UpdateAircraftSeatTemplateCommand(
    int AircraftId,
    IReadOnlyList<UpdateSeatTemplateDto> Seats
) : IRequest<ApiResponse<bool>>;

public class UpdateAircraftSeatTemplateCommandHandler : IRequestHandler<UpdateAircraftSeatTemplateCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAircraftSeatTemplateCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(UpdateAircraftSeatTemplateCommand request, CancellationToken cancellationToken)
    {
        var aircraft = await _unitOfWork.Aircrafts.GetByIdWithDetailsAsync(request.AircraftId, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AircraftId} olan təyyarə tapılmadı.");
        }

        var seatDict = aircraft.Seats.ToDictionary(s => s.Id);
        int updatedCount = 0;

        foreach (var updateDto in request.Seats)
        {
            if (seatDict.TryGetValue(updateDto.SeatId, out var seat))
            {
                seat.SeatClass = updateDto.SeatClass;
                seat.BasePriceMultiplier = Math.Clamp(updateDto.BasePriceMultiplier, 0.5m, 10.0m);
                seat.IsExitRow = updateDto.IsExitRow;
                updatedCount++;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, $"{updatedCount} oturacağın konfiqurasiyası uğurla yeniləndi.");
    }
}
