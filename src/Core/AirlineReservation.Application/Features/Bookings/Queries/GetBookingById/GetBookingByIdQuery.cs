using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Booking;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBookingById;

/// <summary>
/// Query to retrieve comprehensive booking details by primary identifier.
/// Authorized for the booking owner or an administrator.
/// </summary>
public record GetBookingByIdQuery(
    int BookingId,
    Guid? UserId = null,
    bool IsAdmin = false) : IRequest<ApiResponse<BookingDetailsDto>>;
