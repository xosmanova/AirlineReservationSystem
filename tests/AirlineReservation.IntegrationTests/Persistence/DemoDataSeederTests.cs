using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Data;
using AirlineReservation.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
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
    public async Task SeedDemoBookingsAsync_SeedsBookings_And_IsIdempotent()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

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

        int initialBookingsCount = await context.Bookings.CountAsync();

        // Act - Run DemoDataSeeder
        await DemoDataSeeder.SeedDemoBookingsAsync(context);

        // Assert - Bookings should have been seeded
        int seededBookingsCount = await context.Bookings.CountAsync();
        Assert.True(seededBookingsCount > initialBookingsCount, $"Expected bookings count to increase from {initialBookingsCount}, got {seededBookingsCount}.");

        var tickets = await context.Tickets.ToListAsync();
        Assert.NotEmpty(tickets);

        var payments = await context.Payments.ToListAsync();
        Assert.NotEmpty(payments);

        // Verify some payments are Success and some are Refunded (from cancelled bookings)
        Assert.Contains(payments, p => p.Status == PaymentStatus.Success);
        Assert.Contains(payments, p => p.Status == PaymentStatus.Refunded);

        // Verify idempotency: calling seeder again should not add more bookings
        await DemoDataSeeder.SeedDemoBookingsAsync(context);
        int afterSecondRunCount = await context.Bookings.CountAsync();
        Assert.Equal(seededBookingsCount, afterSecondRunCount);
    }
}
