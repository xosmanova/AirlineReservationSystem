using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatInventory;

public sealed record GetFlightSeatInventoryQuery(int FlightId) : IRequest<ApiResponse<FlightSeatInventoryDto>>;

public class GetFlightSeatInventoryQueryHandler : IRequestHandler<GetFlightSeatInventoryQuery, ApiResponse<FlightSeatInventoryDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public GetFlightSeatInventoryQueryHandler(IUnitOfWork unitOfWork, TimeProvider? timeProvider = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<ApiResponse<FlightSeatInventoryDto>> Handle(GetFlightSeatInventoryQuery request, CancellationToken cancellationToken)
    {
        var flight = await _unitOfWork.Flights.GetFlightWithDetailsAsync(request.FlightId, cancellationToken);
        if (flight == null || flight.IsDeleted)
        {
            throw new NotFoundException($"ID {request.FlightId} olan reys tapılmadı.");
        }

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var activeHolds = await _unitOfWork.SeatHolds.GetActiveHoldsByFlightIdAsync(flight.Id, utcNow, cancellationToken);
        var activeHoldsDict = activeHolds.ToDictionary(h => h.SeatId);

        var activeTickets = flight.Tickets
            .Where(t => !t.IsDeleted && !t.IsCancelled &&
                        t.Booking != null && !t.Booking.IsDeleted &&
                        t.Booking.Status != BookingStatus.Cancelled &&
                        t.Booking.Status != BookingStatus.Expired)
            .GroupBy(t => t.SeatId)
            .ToDictionary(g => g.Key, g => g.First());

        var activeBlocks = flight.SeatBlocks
            .Where(b => !b.IsDeleted)
            .GroupBy(b => b.SeatId)
            .ToDictionary(g => g.Key, g => g.First());

        var aircraftSeats = flight.Aircraft?.Seats ?? [];
        var seatItems = new List<SeatInventoryItemDto>();

        foreach (var s in aircraftSeats.OrderBy(s => s.RowNumber).ThenBy(s => s.ColumnLetter))
        {
            var item = new SeatInventoryItemDto
            {
                Id = s.Id,
                AircraftId = s.AircraftId,
                SeatNumber = s.SeatNumber,
                RowNumber = s.RowNumber,
                ColumnLetter = s.ColumnLetter,
                SeatClass = s.SeatClass,
                BasePriceMultiplier = s.BasePriceMultiplier,
                Price = Math.Round(flight.BasePrice * s.BasePriceMultiplier, 2),
                IsWindow = s.IsWindow,
                IsAisle = s.IsAisle,
                IsExitRow = s.IsExitRow
            };

            if (activeBlocks.TryGetValue(s.Id, out var block))
            {
                item.Status = SeatStatus.Blocked;
                item.BlockReason = block.Reason;
                item.BlockedBy = block.BlockedBy;
            }
            else if (activeTickets.TryGetValue(s.Id, out var ticket))
            {
                item.Status = SeatStatus.Occupied;
                item.PassengerName = ticket.Passenger != null
                    ? $"{ticket.Passenger.FirstName} {ticket.Passenger.LastName}"
                    : "Sərnişin";
                item.PnrCode = ticket.Booking?.PnrCode;
            }
            else if (activeHoldsDict.ContainsKey(s.Id))
            {
                item.Status = SeatStatus.Held;
            }
            else
            {
                item.Status = SeatStatus.Available;
            }

            seatItems.Add(item);
        }

        var rows = seatItems
            .GroupBy(s => s.RowNumber)
            .OrderBy(g => g.Key)
            .Select(g => new SeatInventoryRowDto
            {
                RowNumber = g.Key,
                IsExitRow = g.Any(s => s.IsExitRow),
                Seats = g.OrderBy(s => s.ColumnLetter).ToList()
            })
            .ToList();

        int totalSeats = seatItems.Count;
        int blockedCount = seatItems.Count(s => s.Status == SeatStatus.Blocked);
        int occupiedCount = seatItems.Count(s => s.Status == SeatStatus.Occupied);
        int heldCount = seatItems.Count(s => s.Status == SeatStatus.Held);
        int availableCount = seatItems.Count(s => s.Status == SeatStatus.Available);

        var dto = new FlightSeatInventoryDto
        {
            FlightId = flight.Id,
            FlightNumber = flight.FlightNumber,
            AirlineName = flight.Airline?.Name ?? string.Empty,
            AircraftModel = flight.Aircraft?.Model ?? string.Empty,
            OriginAirport = flight.DepartureAirport != null
                ? $"{flight.DepartureAirport.City} ({flight.DepartureAirport.IataCode})"
                : string.Empty,
            DestinationAirport = flight.ArrivalAirport != null
                ? $"{flight.ArrivalAirport.City} ({flight.ArrivalAirport.IataCode})"
                : string.Empty,
            DepartureTimeUtc = flight.DepartureTimeUtc,
            ArrivalTimeUtc = flight.ArrivalTimeUtc,
            Status = flight.Status,
            BasePrice = flight.BasePrice,
            TotalSeats = totalSeats,
            AvailableSeatsCount = availableCount,
            OccupiedSeatsCount = occupiedCount,
            HeldSeatsCount = heldCount,
            BlockedSeatsCount = blockedCount,
            Rows = rows
        };

        return ApiResponse<FlightSeatInventoryDto>.SuccessResult(dto, "Reys oturacaq inventarı uğurla əldə edildi.");
    }
}
