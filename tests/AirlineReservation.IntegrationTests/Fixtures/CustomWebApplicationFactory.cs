using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.IntegrationTests.Fixtures;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestConnectionString =
        "Server=.\\SQLEXPRESS;Database=AirlineReservationDb_Test;Trusted_Connection=True;TrustServerCertificate=True;";

    public const string TestAdminEmail = "admin@airline.test";
    public string TestAdminCredential { get; } = $"AirlineTest!{Guid.NewGuid():N}aA1";
    public string TestJwtKey { get; } = $"{Guid.NewGuid():N}{Guid.NewGuid():N}";

    public int TestFlight1Id { get; private set; }
    public int TestFlight2DelayedId { get; private set; }
    public int TestFlight3CancelledId { get; private set; }
    public int TestDepartureAirportId { get; private set; }
    public int TestArrivalAirportId { get; private set; }

    public MutableTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            // Explicitly clear any user-secrets (secrets.json) source so tests never depend on machine secrets
            for (int i = configBuilder.Sources.Count - 1; i >= 0; i--)
            {
                if (configBuilder.Sources[i] is JsonConfigurationSource jsonSource &&
                    string.Equals(Path.GetFileName(jsonSource.Path), "secrets.json", StringComparison.OrdinalIgnoreCase))
                {
                    configBuilder.Sources.RemoveAt(i);
                }
            }

            // Supply deterministic in-memory configuration overrides
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString,
                ["Seed:Enabled"] = "true",
                ["Seed:AdminEmail"] = TestAdminEmail,
                ["Seed:AdminPassword"] = TestAdminCredential,
                ["Jwt:Issuer"] = "AirlineReservation.API",
                ["Jwt:Audience"] = "AirlineReservation.Client",
                ["Jwt:ExpiryMinutes"] = "60",
                ["Jwt:Key"] = TestJwtKey,
                ["RateLimiting:Login:PermitLimit"] = "100",
                ["RateLimiting:Login:WindowSeconds"] = "60",
                // Contact-form tests share one host; the 429 test uses its own host with the real limit.
                ["RateLimiting:Contact:PermitLimit"] = "100",
                ["RateLimiting:Contact:WindowSeconds"] = "60",
                // Many tests register users, hold seats or ask the assistant from one host and IP;
                // RateLimitingIntegrationTests checks each limit on its own host with a small value.
                ["RateLimiting:Register:PermitLimit"] = "10000",
                ["RateLimiting:SeatHold:PermitLimit"] = "10000",
                ["RateLimiting:AiChat:PermitLimit"] = "10000",
                ["RateLimiting:Review:PermitLimit"] = "10000",
                ["Hold:CleanupEnabled"] = "false"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove existing AppDbContext registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Register AppDbContext with isolated test database
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(TestConnectionString));

            // Replace TimeProvider with a deterministic clock before test flight departure (08:00Z on 2026-11-10)
            var timeDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(TimeProvider));
            if (timeDescriptor != null)
            {
                services.Remove(timeDescriptor);
            }
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public async Task EnsureDatabaseCreatedAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        EnsureTestDatabaseOrThrow(context);

        if (await context.Database.CanConnectAsync() &&
            (await context.Database.GetPendingMigrationsAsync()).Any())
        {
            await context.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID('dbo.SeatHolds', 'U') IS NOT NULL DELETE FROM [SeatHolds];
                IF OBJECT_ID('dbo.Tickets', 'U') IS NOT NULL DELETE FROM [Tickets];
                IF OBJECT_ID('dbo.Bookings', 'U') IS NOT NULL DELETE FROM [Bookings];
                IF OBJECT_ID('dbo.Reviews', 'U') IS NOT NULL DELETE FROM [Reviews];
            ");
        }

        await context.Database.MigrateAsync();
    }

    public async Task ClearTestDataAsync()
    {
        await EnsureDatabaseCreatedAsync();

        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        EnsureTestDatabaseOrThrow(context);

        await context.Database.ExecuteSqlRawAsync(@"
            DELETE FROM [SeatHolds];
            DELETE FROM [FlightSeatBlocks];
            DELETE FROM [Reviews];
            DELETE FROM [ContactMessages];
            DELETE FROM [Tickets];
            DELETE FROM [Bookings];
            DELETE FROM [Passengers];
            DELETE FROM [Seats];
            DELETE FROM [Flights];
            DELETE FROM [Aircrafts];
            DELETE FROM [Airlines];
            DELETE FROM [Airports];
            DELETE FROM [AspNetUserRoles];
            DELETE FROM [AspNetUserClaims];
            DELETE FROM [AspNetUserLogins];
            DELETE FROM [AspNetUserTokens];
            DELETE FROM [AspNetUsers];
            DELETE FROM [AspNetRoleClaims];
            DELETE FROM [AspNetRoles];
        ");

        Clock.SetUtcNow(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));
    }

    public async Task SeedTestDataAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<CustomWebApplicationFactory>>();

        // Seed Identity roles (Admin, Customer) and test Admin using factory in-memory config overrides
        await AppDbContextSeed.SeedIdentityAsync(scope.ServiceProvider, configuration, logger);

        // 1. Airports
        var gyd = new Airport { IataCode = "GYD", Name = "Heydar Aliyev Int.", City = "Baku", Country = "Azerbaijan", TimeZone = "Asia/Baku", Aliases = "Baku,Bakı,Baki,Баку", Latitude = 40.4675, Longitude = 50.0467 };
        var ist = new Airport { IataCode = "IST", Name = "Istanbul Airport", City = "Istanbul", Country = "Turkey", TimeZone = "Europe/Istanbul", Aliases = "Istanbul,İstanbul,Istanbul Airport,Стамбул", Latitude = 41.2753, Longitude = 28.7519 };
        var saw = new Airport { IataCode = "SAW", Name = "Sabiha Gokcen International Airport", City = "Istanbul", Country = "Turkey", TimeZone = "Europe/Istanbul", Aliases = "Istanbul,İstanbul,Sabiha Gökçen,Sabiha Gokcen,Стамбул", Latitude = 40.8986, Longitude = 29.3092 };
        context.Airports.AddRange(gyd, ist, saw);

        // 2. Airline
        var azal = new Airline { Code = "J2", Name = "Azerbaijan Airlines", LogoUrl = "https://azal.az/logo.png" };
        var thy = new Airline { Code = "TK", Name = "Turkish Airlines", LogoUrl = "https://turkishairlines.com/logo.png" };
        context.Airlines.AddRange(azal, thy);

        // 3. Aircrafts
        var a320 = new Aircraft { Model = "Airbus A320", TailNumber = "TEST-A320-1", TotalSeats = 2, Airline = azal };
        var b738 = new Aircraft { Model = "Boeing 737-800", TailNumber = "TEST-B738-1", TotalSeats = 180, Airline = azal };
        context.Aircrafts.AddRange(a320, b738);

        // 4. Seats for a320 (2 seats)
        var s1 = new Seat { Aircraft = a320, SeatNumber = "1A", RowNumber = 1, ColumnLetter = "A", SeatClass = SeatClass.Economy };
        var s2 = new Seat { Aircraft = a320, SeatNumber = "1B", RowNumber = 1, ColumnLetter = "B", SeatClass = SeatClass.Economy };
        context.Seats.AddRange(s1, s2);

        // Reference base date in Baku time: 2026-11-10
        // Local day bounds in UTC: 2026-11-09 20:00:00 UTC to 2026-11-10 20:00:00 UTC
        var depTime = new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc);
        var arrTime = new DateTime(2026, 11, 10, 11, 0, 0, DateTimeKind.Utc);

        // Flight 1: Scheduled, TotalSeats = 2, has 1 active ticket (so 1 available seat)
        var f1 = new Flight
        {
            FlightNumber = "J2-101",
            Airline = azal,
            Aircraft = a320,
            DepartureAirport = gyd,
            ArrivalAirport = ist,
            DepartureTimeUtc = depTime,
            ArrivalTimeUtc = arrTime,
            BasePrice = 150m,
            Stops = 0,
            Status = FlightStatus.Scheduled
        };

        // Flight 2: Delayed status (should be sellable/returned)
        var f2 = new Flight
        {
            FlightNumber = "J2-102",
            Airline = azal,
            Aircraft = b738,
            DepartureAirport = gyd,
            ArrivalAirport = ist,
            DepartureTimeUtc = depTime.AddHours(2),
            ArrivalTimeUtc = arrTime.AddHours(2),
            BasePrice = 200m,
            Stops = 0,
            Status = FlightStatus.Delayed
        };

        // Flight 3: Cancelled status (must NOT be returned)
        var f3 = new Flight
        {
            FlightNumber = "J2-103",
            Airline = azal,
            Aircraft = b738,
            DepartureAirport = gyd,
            ArrivalAirport = ist,
            DepartureTimeUtc = depTime.AddHours(4),
            ArrivalTimeUtc = arrTime.AddHours(4),
            BasePrice = 180m,
            Stops = 0,
            Status = FlightStatus.Cancelled
        };

        context.Flights.AddRange(f1, f2, f3);

        // Seed required owner user for test Booking
        var testUser = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = "customer@airline.test",
            NormalizedUserName = "CUSTOMER@AIRLINE.TEST",
            Email = "customer@airline.test",
            NormalizedEmail = "CUSTOMER@AIRLINE.TEST",
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            FirstName = "Ali",
            LastName = "Aliyev"
        };
        context.Users.Add(testUser);

        // Booking & Ticket for Flight 1 (Seat 1A occupied, leaving 1 free seat on Flight 1)
        var booking = new Booking
        {
            UserId = testUser.Id,
            PnrCode = "TEST01",
            ContactEmail = "test@example.com",
            ContactPhone = "+994501234567",
            Status = BookingStatus.Confirmed,
            TotalAmount = 150m
        };
        context.Bookings.Add(booking);

        var passenger = new Passenger
        {
            FirstName = "Ali",
            LastName = "Aliyev",
            PassportNumber = "A1234567",
            Gender = "Male",
            DateOfBirth = new DateTime(1990, 1, 1)
        };
        context.Passengers.Add(passenger);

        var ticket = new Ticket
        {
            TicketNumber = "ET-TEST-001",
            Flight = f1,
            Booking = booking,
            Passenger = passenger,
            Seat = s1,
            Price = 150m,
            IsCancelled = false
        };
        context.Tickets.Add(ticket);

        // Generate 12 more Scheduled flights on Aircraft b738 for pagination testing (Total 14 eligible flights: f1, f2 + 12 = 14)
        for (int i = 4; i <= 15; i++)
        {
            context.Flights.Add(new Flight
            {
                FlightNumber = $"J2-{100 + i}",
                Airline = azal,
                Aircraft = b738,
                DepartureAirport = gyd,
                ArrivalAirport = ist,
                DepartureTimeUtc = depTime.AddMinutes(i * 10),
                ArrivalTimeUtc = arrTime.AddMinutes(i * 10),
                BasePrice = 150m + i,
                Stops = 0,
                Status = FlightStatus.Scheduled
            });
        }

        await context.SaveChangesAsync();

        TestFlight1Id = f1.Id;
        TestFlight2DelayedId = f2.Id;
        TestFlight3CancelledId = f3.Id;
        TestDepartureAirportId = gyd.Id;
        TestArrivalAirportId = ist.Id;
    }

    private static void EnsureTestDatabaseOrThrow(AppDbContext context)
    {
        EnsureTestDatabaseOrThrow(context.Database.GetConnectionString());
    }

    public static void EnsureTestDatabaseOrThrow(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("SAFETY GUARD: Connection string is missing. Refusing database cleanup.");
        }

        var builder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = builder.InitialCatalog;

        if (string.IsNullOrWhiteSpace(databaseName) ||
            !databaseName.EndsWith("_Test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"SAFETY GUARD: Refusing database cleanup on '{databaseName}'. Integration test cleanup may only run on a database ending with '_Test'.");
        }
    }

    public sealed class MutableTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
    {
        private DateTimeOffset _current = initialUtcNow;

        public override DateTimeOffset GetUtcNow() => _current;

        public void SetUtcNow(DateTimeOffset utcNow) => _current = utcNow;

        public void Advance(TimeSpan delta) => _current = _current.Add(delta);
    }
}
