using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Domain.Entities;
using Xunit;

namespace AirlineReservation.Application.Tests.Helpers;

public class BookingAccessGuardTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherId = Guid.NewGuid();
    private static readonly Booking OwnersBooking = new() { Id = 7, UserId = OwnerId, PnrCode = "AB12CD" };

    [Fact]
    public void Owner_GetsTheBooking()
    {
        Assert.Same(OwnersBooking, BookingAccessGuard.EnsureCanAccess(OwnersBooking, 7, OwnerId, isAdmin: false));
    }

    [Fact]
    public void Admin_GetsAnyBooking()
    {
        Assert.Same(OwnersBooking, BookingAccessGuard.EnsureCanAccess(OwnersBooking, 7, OtherId, isAdmin: true));
    }

    [Fact]
    public void OtherUsersBooking_AndMissingBooking_GiveTheSameNotFound()
    {
        var notOwned = Assert.Throws<NotFoundException>(() => BookingAccessGuard.EnsureCanAccess(OwnersBooking, 7, OtherId, isAdmin: false));
        var missing = Assert.Throws<NotFoundException>(() => BookingAccessGuard.EnsureCanAccess(null, 7, OtherId, isAdmin: false));

        Assert.Equal(missing.Message, notOwned.Message);
    }

    [Fact]
    public void NonAdminWithoutUserId_FailsClosedWith403()
    {
        Assert.Throws<ForbiddenException>(() => BookingAccessGuard.EnsureCanAccess(OwnersBooking, 7, Guid.Empty, isAdmin: false));

        // Even a booking whose owner id is also empty is not returned
        var ownerless = new Booking { Id = 8, UserId = Guid.Empty, PnrCode = "EF34GH" };
        Assert.Throws<ForbiddenException>(() => BookingAccessGuard.EnsureCanAccess(ownerless, 8, Guid.Empty, isAdmin: false));
    }

    [Fact]
    public void MissingBooking_ForAdmin_IsNotFound()
    {
        Assert.Throws<NotFoundException>(() => BookingAccessGuard.EnsureCanAccess(null, 99, OwnerId, isAdmin: true));
    }
}
