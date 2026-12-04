using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftRowSeats;

public sealed record UpdateAircraftRowSeatsCommand(
    int AircraftId,
    int FromRow,
    int ToRow,
    SeatClass SeatClass,
    decimal BasePriceMultiplier,
    bool? IsExitRow = null
) : IRequest<ApiResponse<bool>>;

public class UpdateAircraftRowSeatsCommandHandler : IRequestHandler<UpdateAircraftRowSeatsCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAircraftRowSeatsCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(UpdateAircraftRowSeatsCommand request, CancellationToken cancellationToken)
    {
        if (request.FromRow > request.ToRow)
        {
            throw new BadRequestException("Başlanğıc sıra nömrəsi bitmə sırasından böyük ola bilməz.");
        }

        var aircraft = await _unitOfWork.Aircrafts.GetByIdWithDetailsAsync(request.AircraftId, cancellationToken);
        if (aircraft == null || aircraft.IsDeleted)
        {
            throw new NotFoundException($"ID {request.AircraftId} olan təyyarə tapılmadı.");
        }

        var targetSeats = aircraft.Seats
            .Where(s => s.RowNumber >= request.FromRow && s.RowNumber <= request.ToRow)
            .ToList();

        if (targetSeats.Count == 0)
        {
            throw new BadRequestException($"Göstərilən sıra aralığında ({request.FromRow} - {request.ToRow}) oturacaq tapılmadı.");
        }

        var multiplier = Math.Clamp(request.BasePriceMultiplier, 0.5m, 10.0m);

        foreach (var seat in targetSeats)
        {
            seat.SeatClass = request.SeatClass;
            seat.BasePriceMultiplier = multiplier;
            if (request.IsExitRow.HasValue)
            {
                seat.IsExitRow = request.IsExitRow.Value;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, $"{request.FromRow}-{request.ToRow} sıralarındakı {targetSeats.Count} oturacaq '{request.SeatClass}' sinfinə yeniləndi.");
    }
}
