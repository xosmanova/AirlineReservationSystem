using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Helpers;

/// <summary>
/// Single ownership rule for booking-by-id endpoints (details, boarding pass, cancel, cancel preview).
/// Fails closed and does not reveal whether someone else's booking exists.
/// </summary>
public static class BookingAccessGuard
{
    /// <summary>
    /// Returns the booking when the caller is an admin or its owner.
    /// A missing booking and someone else's booking both give the same 404;
    /// a non-admin call without a user id is a caller bug and gives 403.
    /// </summary>
    public static Booking EnsureCanAccess(Booking? booking, int bookingId, Guid userId, bool isAdmin)
    {
        if (!isAdmin && userId == Guid.Empty)
        {
            throw new ForbiddenException("A signed-in user is required to access this booking.");
        }

        if (booking == null || (!isAdmin && booking.UserId != userId))
        {
            throw new NotFoundException($"Booking with ID {bookingId} was not found.");
        }

        return booking;
    }
}
