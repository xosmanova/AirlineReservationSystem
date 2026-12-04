using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Seats.Commands.BlockFlightSeat;

public sealed record BlockFlightSeatCommand(
    int FlightId,
    int SeatId,
    string? Reason = null,
    string? BlockedBy = null
) : IRequest<ApiResponse<int>>;

public class BlockFlightSeatCommandHandler : IRequestHandler<BlockFlightSeatCommand, ApiResponse<int>>
{
    private readonly IUnitOfWork _unitOfWork;

    public BlockFlightSeatCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<int>> Handle(BlockFlightSeatCommand request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetByIdAsync(request.FlightId, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.FlightId} olan reys tapılmadı.");
        }

        var seat = await _unitOfWork.Seats.GetByIdAsync(request.SeatId, cancellationToken);
        if (seat == null || seat.IsDeleted || seat.AircraftId != flight.AircraftId)
        {
            throw new BadRequestException("Göstərilən oturacaq bu reysin təyyarəsinə aid deyil.");
        }

        // Qayda: booked olanı bloklamaq olmaz
        var hasActiveTicket = await _unitOfWork.Repository<Ticket>().AnyAsync(
            t => t.FlightId == request.FlightId && t.SeatId == request.SeatId && !t.IsDeleted && !t.IsCancelled,
            cancellationToken);

        if (hasActiveTicket)
        {
            throw new ConflictException("Rezerv edilmiş (dolu) oturacağı bloklamaq olmaz.");
        }

        // Artıq bloklanıb-bloklanmadığını yoxla
        var existingBlock = await _unitOfWork.Repository<FlightSeatBlock>().FirstOrDefaultAsync(
            b => b.FlightId == request.FlightId && b.SeatId == request.SeatId && !b.IsDeleted,
            cancellationToken);

        if (existingBlock != null)
        {
            throw new ConflictException("Bu oturacaq bu reys üçün artıq bloklanıb.");
        }

        // Əgər oturacaqda aktiv hold varsa, onu ləğv et
        await _unitOfWork.SeatHolds.DeleteExpiredHoldsForSeatsAsync(
            request.FlightId,
            new[] { request.SeatId },
            DateTime.MaxValue,
            cancellationToken);

        var block = new FlightSeatBlock
        {
            FlightId = request.FlightId,
            SeatId = request.SeatId,
            Reason = request.Reason,
            BlockedBy = request.BlockedBy ?? "Admin"
        };

        await _unitOfWork.Repository<FlightSeatBlock>().AddAsync(block, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ApiResponse<int>.SuccessResult(block.Id, $"Oturacaq ({seat.SeatNumber}) uğurla bloklandı.");
    }
}
