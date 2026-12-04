using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Booking;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBoardingPass;

public record GetBoardingPassQuery(
    int BookingId,
    int? TicketId,
    Guid UserId,
    bool IsAdmin = false) : IRequest<ApiResponse<BoardingPassPdfDto>>;
