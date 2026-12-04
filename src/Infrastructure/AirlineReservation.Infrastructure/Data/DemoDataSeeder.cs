using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Infrastructure.Data;

public static class DemoDataSeeder
{
    public const string DefaultDemoCustomerEmail = "demo.customer@airline.test";
    private const string CustomerRole = "Customer";
    private const string AdminRole = "Admin";

    public static async Task SeedDemoBookingsAsync(
        AppDbContext context,
        ILogger? logger = null,
        IServiceProvider? serviceProvider = null,
        IConfiguration? configuration = null)
    {
        // 1. Ensure or resolve a dedicated non-admin Customer user (never bind demo bookings to Admin)
        var demoUserId = await ResolveOrCreateDemoCustomerIdAsync(context, serviceProvider, configuration, logger);

        // 2. Idempotency check: only seed bookings if fewer than 10 bookings exist
        if (await context.Bookings.CountAsync() >= 10)
        {
            logger?.LogInformation("DemoDataSeeder: Sufficient bookings already exist, skipping seeding.");
            return;
        }

        if (!demoUserId.HasValue || demoUserId.Value == Guid.Empty)
        {
            logger?.LogWarning("DemoDataSeeder: No non-admin demo customer user available (check Seed:DemoCustomerPassword). Skipping demo bookings seeding.");
            return;
        }

        Guid sampleUserId = demoUserId.Value;

        // 3. Fetch flights with their aircraft and seats
        var flights = await context.Flights
            .Include(f => f.Aircraft)
                .ThenInclude(a => a.Seats)
            .OrderBy(f => f.DepartureTimeUtc)
            .Take(12)
            .ToListAsync();

        if (flights.Count == 0)
        {
            logger?.LogWarning("DemoDataSeeder: No flights found. Ensure basic aviation data is seeded first.");
            return;
        }

        // 4. Sample passenger profiles
        var samplePassengerProfiles = new List<(string First, string Last, string Passport, DateTime Dob, string Gender)>
        {
            ("Rashad", "Aliyev", "AA1234567", new DateTime(1990, 5, 12), "Male"),
            ("Leyla", "Mammadova", "AA7654321", new DateTime(1995, 8, 24), "Female"),
            ("Elmir", "Huseynov", "AA9876543", new DateTime(1988, 3, 15), "Male"),
            ("Gunel", "Gasimova", "AA3456789", new DateTime(1992, 11, 30), "Female"),
            ("Kamran", "Rustamli", "AA4567890", new DateTime(1985, 7, 19), "Male"),
            ("Aysel", "Ismayilova", "AA5678901", new DateTime(1998, 2, 8), "Female"),
            ("Tural", "Babayev", "AA6789012", new DateTime(1993, 9, 14), "Male"),
            ("Nigar", "Quliyeva", "AA7890123", new DateTime(1996, 12, 5), "Female"),
            ("Fuad", "Kerimov", "AA8901234", new DateTime(1987, 4, 22), "Male"),
            ("Sevda", "Agayeva", "AA9012345", new DateTime(1994, 6, 17), "Female")
        };

        var passengers = new List<Passenger>();
        foreach (var profile in samplePassengerProfiles)
        {
            var p = new Passenger
            {
                FirstName = profile.First,
                LastName = profile.Last,
                PassportNumber = profile.Passport,
                DateOfBirth = profile.Dob,
                Gender = profile.Gender
            };
            passengers.Add(p);
        }
        await context.Passengers.AddRangeAsync(passengers);
        await context.SaveChangesAsync();

        // 5. Track already booked seat IDs per flight to avoid unique index violation
        var bookedSeatsMap = await context.Tickets
            .Where(t => !t.IsDeleted && !t.IsCancelled)
            .GroupBy(t => t.FlightId)
            .ToDictionaryAsync(g => g.Key, g => g.Select(t => t.SeatId).ToHashSet());

        var random = new Random(42);
        var now = DateTime.UtcNow;
        var pnrLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        var newBookings = new List<Booking>();
        var newTickets = new List<Ticket>();
        var newPayments = new List<Payment>();

        int pnrSequence = 100;
        int ticketSequence = 5000;

        // Distribute bookings across the last 14 days
        for (int dayOffset = 13; dayOffset >= 0; dayOffset--)
        {
            var bookingDate = now.Date.AddDays(-dayOffset).AddHours(9 + (dayOffset % 10)).AddMinutes((dayOffset * 17) % 60);

            // 1 to 2 bookings per day
            int bookingsCountToday = 1 + (dayOffset % 2);

            for (int b = 0; b < bookingsCountToday; b++)
            {
                var flightIndex = (dayOffset * 2 + b) % flights.Count;
                var flight = flights[flightIndex];

                if (!bookedSeatsMap.TryGetValue(flight.Id, out var flightBookedSeats))
                {
                    flightBookedSeats = new HashSet<int>();
                    bookedSeatsMap[flight.Id] = flightBookedSeats;
                }

                // Available seats for this aircraft that haven't been booked yet
                var availableSeats = flight.Aircraft.Seats
                    .Where(s => !flightBookedSeats.Contains(s.Id))
                    .ToList();

                if (availableSeats.Count == 0)
                {
                    continue;
                }

                // Decide passenger & seat count: 1 or 2
                int passengerCount = Math.Min(availableSeats.Count, 1 + (b % 2));
                var assignedSeats = availableSeats.Take(passengerCount).ToList();
                foreach (var s in assignedSeats)
                {
                    flightBookedSeats.Add(s.Id);
                }

                // Pick passenger(s)
                var pIndex = (pnrSequence + b) % passengers.Count;
                var mainPassenger = passengers[pIndex];

                // 2 bookings out of the set will be cancelled to show cancellation rate
                bool isCancelled = (dayOffset == 4 && b == 0) || (dayOffset == 10 && b == 0);

                var pnrChars = new char[6];
                int tempSeq = pnrSequence;
                for (int c = 0; c < 6; c++)
                {
                    pnrChars[c] = pnrLetters[(tempSeq + c * 7) % pnrLetters.Length];
                }
                var pnrCode = new string(pnrChars);
                pnrSequence++;

                decimal ticketBasePrice = flight.BasePrice > 0 ? flight.BasePrice : 180m;
                decimal bookingTotal = 0m;

                var booking = new Booking
                {
                    PnrCode = pnrCode,
                    UserId = sampleUserId,
                    Status = isCancelled ? BookingStatus.Cancelled : BookingStatus.Confirmed,
                    ContactEmail = $"{mainPassenger.FirstName.ToLower()}.{mainPassenger.LastName.ToLower()}@example.com",
                    ContactPhone = $"+99450{random.Next(2000000, 9999999)}",
                    CreatedAt = bookingDate,
                    CancelledAtUtc = isCancelled ? bookingDate.AddHours(2) : null
                };

                var bookingTickets = new List<Ticket>();
                for (int t = 0; t < passengerCount; t++)
                {
                    var seat = assignedSeats[t];
                    var passenger = passengers[(pIndex + t) % passengers.Count];
                    decimal seatMultiplier = seat.BasePriceMultiplier > 0 ? seat.BasePriceMultiplier : (seat.SeatClass == SeatClass.Business ? 1.8m : seat.SeatClass == SeatClass.First ? 2.5m : 1.0m);
                    decimal price = Math.Round(ticketBasePrice * seatMultiplier, 2);
                    bookingTotal += price;

                    var ticket = new Ticket
                    {
                        TicketNumber = $"ET-DEMO-{ticketSequence++}",
                        Booking = booking,
                        FlightId = flight.Id,
                        PassengerId = passenger.Id,
                        SeatId = seat.Id,
                        Price = price,
                        IsCancelled = isCancelled,
                        CancelledAtUtc = isCancelled ? bookingDate.AddHours(2) : null,
                        CreatedAt = bookingDate
                    };
                    bookingTickets.Add(ticket);
                    newTickets.Add(ticket);
                }

                booking.TotalAmount = bookingTotal;
                if (isCancelled)
                {
                    booking.RefundAmount = Math.Round(bookingTotal * 0.8m, 2);
                }

                var payment = new Payment
                {
                    Booking = booking,
                    Amount = bookingTotal,
                    PaymentDate = bookingDate,
                    PaymentMethod = "CreditCard",
                    TransactionReference = $"TXN-DEMO-{pnrCode}",
                    Status = isCancelled ? PaymentStatus.Refunded : PaymentStatus.Success,
                    CreatedAt = bookingDate
                };

                booking.Payment = payment;
                newBookings.Add(booking);
                newPayments.Add(payment);
            }
        }

        await context.Bookings.AddRangeAsync(newBookings);
        await context.Tickets.AddRangeAsync(newTickets);
        await context.Payments.AddRangeAsync(newPayments);
        await context.SaveChangesAsync();

        logger?.LogInformation(
            "DemoDataSeeder successfully seeded {BookingCount} bookings, {TicketCount} tickets, and {PaymentCount} payments.",
            newBookings.Count,
            newTickets.Count,
            newPayments.Count);
    }

    /// <summary>
    /// Seeds or refreshes a live demo flight (SKY-777) that is permanently in-flight (departure = now - 1h, arrival = now + 1.5h)
    /// to enable instant, spectacular live tracking on the Leaflet map during presentations and defense.
    /// </summary>
    public static async Task SeedLiveTrackingDemoFlightAsync(AppDbContext context, ILogger? logger = null)
    {
        var existingLive = await context.Flights
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .FirstOrDefaultAsync(f => f.FlightNumber == "SKY-777");

        var now = DateTime.UtcNow;
        if (existingLive != null)
        {
            existingLive.DepartureTimeUtc = now.AddHours(-1);
            existingLive.ArrivalTimeUtc = now.AddHours(1.5);
            // Status is deliberately left alone: resetting it would bypass FlightStatusTransitions
            // (e.g. revive a flight an admin cancelled or landed). Only a new flight starts as Scheduled.
            await context.SaveChangesAsync();
            return;
        }

        var depAirport = await context.Airports.FirstOrDefaultAsync(a => a.IataCode == "GYD");
        var arrAirport = await context.Airports.FirstOrDefaultAsync(a => a.IataCode == "IST");
        var airline = await context.Airlines.FirstOrDefaultAsync();
        var aircraft = await context.Aircrafts.FirstOrDefaultAsync();

        if (depAirport == null || arrAirport == null || airline == null || aircraft == null)
        {
            return;
        }

        var liveFlight = new Flight
        {
            FlightNumber = "SKY-777",
            AirlineId = airline.Id,
            AircraftId = aircraft.Id,
            DepartureAirportId = depAirport.Id,
            ArrivalAirportId = arrAirport.Id,
            DepartureTimeUtc = now.AddHours(-1),
            ArrivalTimeUtc = now.AddHours(1.5),
            BasePrice = 320m,
            Stops = 0,
            Status = Domain.Enums.FlightStatus.Scheduled
        };

        context.Flights.Add(liveFlight);
        await context.SaveChangesAsync();
        logger?.LogInformation("DemoDataSeeder: Seeded live demo flight SKY-777 (GYD -> IST, EnRoute).");
    }

    private static async Task<Guid?> ResolveOrCreateDemoCustomerIdAsync(
        AppDbContext context,
        IServiceProvider? serviceProvider,
        IConfiguration? configuration,
        ILogger? logger)
    {
        string demoEmail = string.IsNullOrWhiteSpace(configuration?["Seed:DemoCustomerEmail"])
            ? DefaultDemoCustomerEmail
            : configuration["Seed:DemoCustomerEmail"]!;

        if (serviceProvider is not null)
        {
            var userManager = serviceProvider.GetService<UserManager<AppUser>>();
            var roleManager = serviceProvider.GetService<RoleManager<AppRole>>();

            if (userManager is not null && roleManager is not null)
            {
                if (!await roleManager.RoleExistsAsync(CustomerRole))
                {
                    await roleManager.CreateAsync(new AppRole(CustomerRole));
                }

                var existing = await userManager.FindByEmailAsync(demoEmail);
                if (existing is not null)
                {
                    if (await userManager.IsInRoleAsync(existing, AdminRole))
                    {
                        logger?.LogWarning("DemoDataSeeder: User {Email} has Admin role; refusing to attach demo bookings to an Admin account.", ContactMaskHelper.MaskEmail(demoEmail));
                        return null;
                    }

                    if (!await userManager.IsInRoleAsync(existing, CustomerRole))
                    {
                        await userManager.AddToRoleAsync(existing, CustomerRole);
                    }

                    return existing.Id;
                }

                string? demoPassword = configuration?["Seed:DemoCustomerPassword"];
                if (string.IsNullOrWhiteSpace(demoPassword))
                {
                    logger?.LogWarning("DemoDataSeeder: Seed:DemoCustomerPassword is missing or empty. Skipping demo customer creation.");
                    return null;
                }

                var demoUser = new AppUser
                {
                    UserName = demoEmail,
                    Email = demoEmail,
                    EmailConfirmed = true,
                    FirstName = "Demo",
                    LastName = "Customer",
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(demoUser, demoPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(demoUser, CustomerRole);
                    logger?.LogInformation("DemoDataSeeder: Demo customer user {Email} created successfully with Customer role.", ContactMaskHelper.MaskEmail(demoEmail));
                    return demoUser.Id;
                }

                var errorCodes = string.Join(", ", createResult.Errors.Select(e => e.Code));
                logger?.LogWarning("DemoDataSeeder: Failed to create demo customer {Email} ({ErrorCodes}).", ContactMaskHelper.MaskEmail(demoEmail), errorCodes);
                return null;
            }
        }

        var adminRoleId = await context.Roles
            .Where(r => r.Name == AdminRole)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync();

        var customerRoleId = await context.Roles
            .Where(r => r.Name == CustomerRole)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync();

        if (customerRoleId.HasValue)
        {
            var customerId = await context.UserRoles
                .Where(ur => ur.RoleId == customerRoleId.Value &&
                             (!adminRoleId.HasValue || !context.UserRoles.Any(a => a.UserId == ur.UserId && a.RoleId == adminRoleId.Value)))
                .Select(ur => (Guid?)ur.UserId)
                .FirstOrDefaultAsync();

            if (customerId.HasValue)
            {
                return customerId.Value;
            }
        }

        // Legacy single-argument caller without Identity services: generate non-admin ID rather than selecting Admin
        return Guid.NewGuid();
    }
}
