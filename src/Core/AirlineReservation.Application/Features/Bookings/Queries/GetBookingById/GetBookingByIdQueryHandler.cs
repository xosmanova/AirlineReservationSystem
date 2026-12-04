using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBookingById;

/// <summary>
/// Handles retrieving booking details by primary ID with ownership and admin access verification.
/// </summary>
public class GetBookingByIdQueryHandler : IRequestHandler<GetBookingByIdQuery, ApiResponse<BookingDetailsDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetBookingByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<BookingDetailsDto>> Handle(
        GetBookingByIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Owner or admin only; someone else's booking is reported as not found
        var booking = BookingAccessGuard.EnsureCanAccess(
            await _unitOfWork.Bookings.GetByIdWithDetailsAsync(request.BookingId, trackChanges: false, cancellationToken),
            request.BookingId,
            request.UserId,
            request.IsAdmin);

        var dto = booking.ToDetailsDto();
        return ApiResponse<BookingDetailsDto>.SuccessResult(dto, "Booking details retrieved successfully.");
    }
}
