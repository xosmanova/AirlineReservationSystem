using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Booking;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetAdminBookings;

/// <summary>
/// Query to retrieve a paginated and filtered list of bookings for administrative management.
/// </summary>
public record GetAdminBookingsQuery(
    string? Search = null,
    string? Status = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null,
    int PageNumber = 1,
    int PageSize = 10) : IRequest<ApiResponse<PagedResult<AdminBookingDto>>>;
