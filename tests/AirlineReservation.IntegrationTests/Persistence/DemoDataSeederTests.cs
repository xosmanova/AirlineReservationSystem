using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Features.Bookings.Commands.Checkout;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Data;
using AirlineReservation.Infrastructure.Identity.Entities;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AirlineReservation.IntegrationTests.Persistence;

public class DemoDataSeederTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;

    public DemoDataSeederTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.EnsureDatabaseCreatedAsync();
        await _factory.ClearTestDataAsync();
        await _factory.SeedTestDataAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SeedDemoBookingsAsync_SeedsBookingsForDedicatedCustomer_And_IsIdempotent()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        // Arrange - Ensure aircrafts have a few extra test seats so multiple flights can be booked
        var aircrafts = await context.Aircrafts.Include(a => a.Seats).ToListAsync();
        foreach (var ac in aircrafts)
        {
            var existingSeatNumbers = ac.Seats.Select(s => s.SeatNumber).ToHashSet();
            for (int r = 10; r <= 15; r++)
            {
                foreach (var col in new[] { "A", "B", "C", "D", "E", "F" })
                {
                    var seatNum = $"{r}{col}";
                    if (!existingSeatNumbers.Contains(seatNum))
                    {
                        var seat = new Domain.Entities.Seat
                        {
                            AircraftId = ac.Id,
                            SeatNumber = seatNum,
                            RowNumber = r,
                            ColumnLetter = col,
                            SeatClass = r <= 11 ? SeatClass.Business : SeatClass.Economy
                        };
                        context.Seats.Add(seat);
                    }
                }
            }
        }
        await context.SaveChangesAsync();

        var demoConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:DemoCustomerPassword"] = $"DemoCust!{Guid.NewGuid():N}aA1"
            })
            .Build();

        int initialBookingsCount = await context.Bookings.CountAsync();

        // Act - Run DemoDataSeeder with serviceProvider & config
        await DemoDataSeeder.SeedDemoBookingsAsync(context, null, scope.ServiceProvider, demoConfig);

        // Assert - Dedicated demo customer created with Customer role (not Admin)
        var demoCustomer = await userManager.FindByEmailAsync(DemoDataSeeder.DefaultDemoCustomerEmail);
        Assert.NotNull(demoCustomer);
        Assert.True(await userManager.IsInRoleAsync(demoCustomer, "Customer"));
        Assert.False(await userManager.IsInRoleAsync(demoCustomer, "Admin"));

        var adminUser = await userManager.FindByEmailAsync(CustomWebApplicationFactory.TestAdminEmail);
        Assert.NotNull(adminUser);

        // Bookings should have been seeded and owned by demoCustomer, NOT admin
        int seededBookingsCount = await context.Bookings.CountAsync();
        Assert.True(seededBookingsCount > initialBookingsCount, $"Expected bookings count to increase from {initialBookingsCount}, got {seededBookingsCount}.");

        var seededDemoBookings = await context.Bookings
            .Where(b => b.UserId == demoCustomer.Id)
            .ToListAsync();
        Assert.NotEmpty(seededDemoBookings);
        Assert.Equal(seededBookingsCount - initialBookingsCount, seededDemoBookings.Count);

        bool anyOwnedByAdmin = await context.Bookings.AnyAsync(b => b.UserId == adminUser.Id);
        Assert.False(anyOwnedByAdmin);

        var tickets = await context.Tickets.ToListAsync();
        Assert.NotEmpty(tickets);

        var payments = await context.Payments.ToListAsync();
        Assert.NotEmpty(payments);

        // Verify some payments are Success and some are Refunded (from cancelled bookings)
        Assert.Contains(payments, p => p.Status == PaymentStatus.Success);
        Assert.Contains(payments, p => p.Status == PaymentStatus.Refunded);

        // Verify idempotency: calling seeder again should not add more bookings
        await DemoDataSeeder.SeedDemoBookingsAsync(context, null, scope.ServiceProvider, demoConfig);
        int afterSecondRunCount = await context.Bookings.CountAsync();
        Assert.Equal(seededBookingsCount, afterSecondRunCount);
    }

    [Fact]
    public async Task SeedDemoBookingsAsync_GeneratesRealisticBookings()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await AddExtraSeatsAsync(context);
        var now = _factory.Clock.GetUtcNow().UtcDateTime;

        // A live tracking flight departing today, earlier than every other candidate: it must stay untouched
        var template = await context.Flights.AsNoTracking().FirstAsync(f => f.Status == FlightStatus.Scheduled);
        var liveFlight = new Flight
        {
            FlightNumber = DemoDataSeeder.LiveTrackingFlightNumber,
            AirlineId = template.AirlineId,
            AircraftId = template.AircraftId,
            DepartureAirportId = template.DepartureAirportId,
            ArrivalAirportId = template.ArrivalAirportId,
            DepartureTimeUtc = now.AddHours(4),
            ArrivalTimeUtc = now.AddHours(6),
            BasePrice = 320m,
            Status = FlightStatus.Scheduled
        };
        context.Flights.Add(liveFlight);
        await context.SaveChangesAsync();

        await DemoDataSeeder.SeedDemoBookingsAsync(context, null, scope.ServiceProvider, DemoConfig());

        context.ChangeTracker.Clear();
        var allBookings = await context.Bookings.AsNoTracking()
            .Include(b => b.Payment)
            .Include(b => b.Tickets).ThenInclude(t => t.Flight)
            .Include(b => b.Tickets).ThenInclude(t => t.Passenger)
            .ToListAsync();
        var bookings = allBookings
            .Where(b => b.Payment?.TransactionReference.StartsWith(DemoDataSeeder.DemoTransactionPrefix) == true)
            .ToList();
        Assert.True(bookings.Count >= 40, $"Expected at least 40 bookings, got {bookings.Count}.");

        var policy = new CancellationPolicyService();
        foreach (var booking in bookings)
        {
            var departure = booking.Tickets.Min(t => t.Flight.DepartureTimeUtc);

            // Booked 1-30 days before the flight, never in the future
            Assert.True(booking.CreatedAt <= departure.AddDays(-1), $"{booking.PnrCode}: booked {booking.CreatedAt:o}, departs {departure:o}.");
            Assert.True(booking.CreatedAt >= departure.AddDays(-30), $"{booking.PnrCode}: booked more than 30 days before departure.");
            Assert.True(booking.CreatedAt <= now);
            Assert.All(booking.Tickets, t => Assert.Equal(booking.CreatedAt, t.CreatedAt));
            Assert.EndsWith("@example.com", booking.ContactEmail);
            Assert.Equal(booking.TotalAmount, booking.Tickets.Sum(t => t.Price));

            if (booking.Status == BookingStatus.Cancelled)
            {
                Assert.True(departure <= now, "Only past flights have cancelled demo bookings.");
                Assert.NotNull(booking.CancelledAtUtc);
                Assert.InRange(booking.CancelledAtUtc!.Value, booking.CreatedAt, departure);
                var expected = policy.CalculateRefund(booking.TotalAmount, departure, booking.CancelledAtUtc.Value);
                Assert.True(expected.CanCancel);
                Assert.Equal(expected.RefundAmount, booking.RefundAmount);
                Assert.Equal(PaymentStatus.Refunded, booking.Payment!.Status);
                Assert.All(booking.Tickets, t => Assert.True(t.IsCancelled));
            }
            else
            {
                Assert.Equal(departure <= now ? BookingStatus.Completed : BookingStatus.Confirmed, booking.Status);
                Assert.Equal(PaymentStatus.Success, booking.Payment!.Status);
                Assert.All(booking.Tickets, t => Assert.False(t.IsCancelled));
            }
        }

        Assert.Contains(bookings, b => b.Status == BookingStatus.Completed);
        Assert.Contains(bookings, b => b.Status == BookingStatus.Cancelled);
        Assert.Contains(bookings, b => b.Status == BookingStatus.Confirmed);

        // Flights on every day from 30 days ago to 2 weeks ahead; bookings spread over many days
        var flightDays = bookings.SelectMany(b => b.Tickets)
            .Select(t => (t.Flight.DepartureTimeUtc.Date - now.Date).Days)
            .ToHashSet();
        Assert.Equal(Enumerable.Range(-DemoDataSeeder.PastDays, DemoDataSeeder.PastDays + DemoDataSeeder.FutureDays + 1), flightDays.Order());
        Assert.True(bookings.Select(b => b.CreatedAt.Date).Distinct().Count() >= 20);
        Assert.All(bookings.SelectMany(b => b.Tickets).Where(t => t.Flight.DepartureTimeUtc <= now),
            t => Assert.Equal(FlightStatus.Landed, t.Flight.Status));

        // Checkout passport rule: one passport never holds two active tickets whose time windows overlap
        var buffer = CheckoutCommandHandler.FlightOverlapBuffer;
        var activeTickets = allBookings.SelectMany(b => b.Tickets).Where(t => !t.IsCancelled).ToList();
        foreach (var group in activeTickets.GroupBy(t => PassportNumberHelper.Normalize(t.Passenger.PassportNumber)))
        {
            var list = group.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    bool overlaps = list[i].Flight.DepartureTimeUtc - buffer < list[j].Flight.ArrivalTimeUtc &&
                                    list[j].Flight.DepartureTimeUtc - buffer < list[i].Flight.ArrivalTimeUtc;
                    Assert.False(overlaps, $"Passport {group.Key} is on overlapping flights.");
                }
            }
        }

        // Reviews only from Completed or Confirmed bookings, written after landing
        var reviews = await context.Reviews.AsNoTracking().ToListAsync();
        Assert.NotEmpty(reviews);
        foreach (var review in reviews)
        {
            var source = activeTickets.FirstOrDefault(t =>
                t.Flight.FlightNumber == review.FlightNumber &&
                $"{t.Passenger.FirstName} {t.Passenger.LastName}" == review.PassengerName &&
                t.Flight.ArrivalTimeUtc < review.CreatedAt);
            Assert.NotNull(source);
            Assert.Contains(allBookings.Single(b => b.Tickets.Any(t => t.Id == source.Id)).Status, new[] { BookingStatus.Completed, BookingStatus.Confirmed });
            Assert.True(review.CreatedAt <= now);
        }

        // The live tracking flight is not used or changed
        var liveAfter = await context.Flights.AsNoTracking().SingleAsync(f => f.FlightNumber == DemoDataSeeder.LiveTrackingFlightNumber);
        Assert.Equal(liveFlight.DepartureTimeUtc, liveAfter.DepartureTimeUtc);
        Assert.Equal(liveFlight.ArrivalTimeUtc, liveAfter.ArrivalTimeUtc);
        Assert.Equal(FlightStatus.Scheduled, liveAfter.Status);
        Assert.False(await context.Tickets.AnyAsync(t => t.FlightId == liveAfter.Id));
    }

    private static IConfiguration DemoConfig() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seed:DemoCustomerPassword"] = $"DemoCust!{Guid.NewGuid():N}aA1"
        })
        .Build();

    private static async Task AddExtraSeatsAsync(AppDbContext context)
    {
        var aircrafts = await context.Aircrafts.Include(a => a.Seats).ToListAsync();
        foreach (var ac in aircrafts)
        {
            var existingSeatNumbers = ac.Seats.Select(s => s.SeatNumber).ToHashSet();
            for (int r = 10; r <= 15; r++)
            {
                foreach (var col in new[] { "A", "B", "C", "D", "E", "F" })
                {
                    if (!existingSeatNumbers.Contains($"{r}{col}"))
                    {
                        context.Seats.Add(new Seat { AircraftId = ac.Id, SeatNumber = $"{r}{col}", RowNumber = r, ColumnLetter = col, SeatClass = r <= 11 ? SeatClass.Business : SeatClass.Economy });
                    }
                }
            }
        }

        await context.SaveChangesAsync();
    }
}
