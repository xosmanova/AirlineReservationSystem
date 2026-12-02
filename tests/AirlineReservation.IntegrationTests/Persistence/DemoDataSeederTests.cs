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
}
