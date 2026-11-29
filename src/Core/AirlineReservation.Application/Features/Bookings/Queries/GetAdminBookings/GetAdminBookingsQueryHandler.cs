using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using MediatR;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetAdminBookings;

/// <summary>
/// Handles admin query for retrieving filtered and paginated bookings.
/// </summary>
public class GetAdminBookingsQueryHandler : IRequestHandler<GetAdminBookingsQuery, ApiResponse<PagedResult<AdminBookingDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAdminBookingsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<PagedResult<AdminBookingDto>>> Handle(
        GetAdminBookingsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pagedBookings = await _unitOfWork.Bookings.GetAdminBookingsAsync(
            request.Search,
            request.Status,
            request.FromDate,
            request.ToDate,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var dtos = pagedBookings.Items
            .Select(b => b.ToAdminDto())
            .ToList();

        var result = new PagedResult<AdminBookingDto>(
            dtos,
            pagedBookings.TotalCount,
            pagedBookings.Page,
            pagedBookings.PageSize);

        return ApiResponse<PagedResult<AdminBookingDto>>.SuccessResult(result, "Bookings retrieved successfully.");
    }
}
