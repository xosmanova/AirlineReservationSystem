using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Seats.Commands.UnblockFlightSeat;

public sealed record UnblockFlightSeatCommand(
    int FlightId,
    int SeatId
) : IRequest<ApiResponse<bool>>;

public class UnblockFlightSeatCommandHandler : IRequestHandler<UnblockFlightSeatCommand, ApiResponse<bool>>
{
    private readonly IUnitOfWork _unitOfWork;

    public UnblockFlightSeatCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<bool>> Handle(UnblockFlightSeatCommand request, CancellationToken cancellationToken)
    {
        var block = await _unitOfWork.Repository<FlightSeatBlock>().FirstOrDefaultAsync(
            b => b.FlightId == request.FlightId && b.SeatId == request.SeatId && !b.IsDeleted,
            cancellationToken);

        if (block == null)
        {
            throw new NotFoundException("Bu reys üçün aktiv bloklanmış oturacaq tapılmadı.");
        }

        block.IsDeleted = true;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<bool>.SuccessResult(true, "Oturacaq blokdan çıxarıldı.");
    }
}
