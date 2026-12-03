using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBoardingPass;

public class GetBoardingPassQueryHandler : IRequestHandler<GetBoardingPassQuery, ApiResponse<BoardingPassPdfDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBoardingPassGenerator _boardingPassGenerator;

    public GetBoardingPassQueryHandler(IUnitOfWork unitOfWork, IBoardingPassGenerator boardingPassGenerator)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _boardingPassGenerator = boardingPassGenerator ?? throw new ArgumentNullException(nameof(boardingPassGenerator));
    }

    public async Task<ApiResponse<BoardingPassPdfDto>> Handle(GetBoardingPassQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var booking = await _unitOfWork.Bookings.GetByIdWithDetailsAsync(
            request.BookingId,
            trackChanges: false,
            cancellationToken);

        if (booking == null)
        {
            throw new NotFoundException($"Booking with ID {request.BookingId} was not found.");
        }

        // Ownership verification: non-admin users can only view their own bookings
        if (!request.IsAdmin && request.UserId.HasValue && booking.UserId != request.UserId.Value)
        {
            throw new ForbiddenException("You do not have permission to download the boarding pass for this booking.");
        }

        // Status verification: boarding passes can only be generated for Confirmed bookings
        if (booking.Status != BookingStatus.Confirmed)
        {
            throw new BadRequestException("Boarding pass can only be generated for Confirmed bookings.");
        }

        // Pick specific ticket or first non-cancelled ticket
        Ticket? ticket = null;
        if (request.TicketId.HasValue)
        {
            ticket = booking.Tickets.FirstOrDefault(t => t.Id == request.TicketId.Value && !t.IsCancelled);
            if (ticket == null)
            {
                throw new NotFoundException($"Active ticket with ID {request.TicketId.Value} was not found in booking {booking.PnrCode}.");
            }
        }
        else
        {
            ticket = booking.Tickets.FirstOrDefault(t => !t.IsCancelled);
            if (ticket == null)
            {
                throw new NotFoundException($"No active tickets found in booking {booking.PnrCode}.");
            }
        }

        var flight = ticket.Flight;
        var passenger = ticket.Passenger;
        var seat = ticket.Seat;

        var model = new BoardingPassModel
        {
            PnrCode = booking.PnrCode,
            TicketNumber = ticket.TicketNumber,
            PassengerName = $"{passenger?.FirstName} {passenger?.LastName}".Trim(),
            PassportNumber = passenger?.PassportNumber ?? "---",
            FlightNumber = flight?.FlightNumber ?? "---",
            AirlineName = flight?.Airline?.Name ?? "SkyReserve Airline",
            AirlineCode = flight?.Airline?.Code ?? "SK",
            AircraftModel = flight?.Aircraft?.Model ?? "Airbus A320",
            DepartureAirportCode = flight?.DepartureAirport?.IataCode ?? "GYD",
            DepartureAirportName = flight?.DepartureAirport?.Name ?? "Baku Airport",
            DepartureCity = flight?.DepartureAirport?.City ?? "Baku",
            DepartureTimeZone = flight?.DepartureAirport?.TimeZone ?? string.Empty,
            ArrivalAirportCode = flight?.ArrivalAirport?.IataCode ?? "IST",
            ArrivalAirportName = flight?.ArrivalAirport?.Name ?? "Istanbul Airport",
            ArrivalCity = flight?.ArrivalAirport?.City ?? "Istanbul",
            ArrivalTimeZone = flight?.ArrivalAirport?.TimeZone ?? string.Empty,
            DepartureTimeUtc = flight?.DepartureTimeUtc ?? DateTime.UtcNow,
            ArrivalTimeUtc = flight?.ArrivalTimeUtc ?? DateTime.UtcNow.AddHours(2),
            SeatNumber = seat?.SeatNumber ?? "1A",
            SeatClass = seat?.SeatClass.ToString() ?? "Economy",
            Gate = "B04",
            Terminal = "T1",
            BaggageOption = ticket.BaggageOption ?? "Standard",
            MealOption = ticket.MealOption ?? "Standard"
        };

        var pdfBytes = await _boardingPassGenerator.GenerateBoardingPassPdfAsync(model, cancellationToken);
        var fileName = $"BoardingPass_{booking.PnrCode}_{model.SeatNumber}.pdf";

        var result = new BoardingPassPdfDto
        {
            FileBytes = pdfBytes,
            FileName = fileName,
            ContentType = "application/pdf"
        };

        return ApiResponse<BoardingPassPdfDto>.SuccessResult(result, "Boarding pass generated successfully.");
    }
}
