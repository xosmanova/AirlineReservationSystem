using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatBlocks;

public sealed record GetFlightSeatBlocksQuery(int FlightId) : IRequest<ApiResponse<IReadOnlyList<FlightSeatBlockDto>>>;

public class GetFlightSeatBlocksQueryHandler : IRequestHandler<GetFlightSeatBlocksQuery, ApiResponse<IReadOnlyList<FlightSeatBlockDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFlightSeatBlocksQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<IReadOnlyList<FlightSeatBlockDto>>> Handle(GetFlightSeatBlocksQuery request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetByIdAsync(request.FlightId, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.FlightId} olan reys tapılmadı.");
        }

        var blocks = await _unitOfWork.Repository<FlightSeatBlock>().FindAsync(
            b => b.FlightId == request.FlightId && !b.IsDeleted,
            cancellationToken);

        var seatIds = blocks.Select(b => b.SeatId).Distinct().ToList();
        var seats = await _unitOfWork.Seats.FindAsync(s => seatIds.Contains(s.Id), cancellationToken);
        var seatsDict = seats.ToDictionary(s => s.Id);

        var result = blocks.Select(b => new FlightSeatBlockDto
        {
            Id = b.Id,
            FlightId = b.FlightId,
            SeatId = b.SeatId,
            SeatNumber = seatsDict.TryGetValue(b.SeatId, out var s) ? s.SeatNumber : $"Seat #{b.SeatId}",
            Reason = b.Reason,
            BlockedBy = b.BlockedBy,
            CreatedAt = b.CreatedAt
        }).ToList();

        return ApiResponse<IReadOnlyList<FlightSeatBlockDto>>.SuccessResult(result, "Bloklanmış oturacaqlar əldə edildi.");
    }
}
