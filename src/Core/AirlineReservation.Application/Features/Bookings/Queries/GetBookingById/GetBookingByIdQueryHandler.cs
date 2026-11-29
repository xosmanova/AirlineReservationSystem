using AirlineReservation.Application.Common.Exceptions;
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
            throw new ForbiddenException("You do not have permission to view this booking.");
        }

        var dto = booking.ToDetailsDto();
        return ApiResponse<BookingDetailsDto>.SuccessResult(dto, "Booking details retrieved successfully.");
    }
}
