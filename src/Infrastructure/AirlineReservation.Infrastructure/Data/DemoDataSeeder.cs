using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Generators;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Services;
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

/// <summary>
/// Demo bookings for the dashboard, shaped like real checkout and cancellation data:
/// flights on every day of the last <see cref="PastDays"/> days, today and the next <see cref="FutureDays"/> days;
/// each booking made 1-30 days before its flight and never in the future; past flights' bookings
/// Completed (a few Cancelled with the CancellationPolicyService refund), future ones Confirmed;
/// one passenger and passport per ticket, so the checkout passport overlap rule always holds.
/// All times come from TimeProvider. The live tracking flight (SKY-777) is never used.
/// </summary>
public static class DemoDataSeeder
{
    public const string DefaultDemoCustomerEmail = "demo.customer@airline.test";
    public const string LiveTrackingFlightNumber = "SKY-777";
    public const string DemoTransactionPrefix = "TXN-DEMO-";
    public const string DemoTicketPrefix = "ET-DEMO-";
    public const string DemoPassportPrefix = "DM";
    public const int PastDays = 30;
    public const int FutureDays = 14;

    private const string CustomerRole = "Customer";
    private const string AdminRole = "Admin";

    /// <summary>A future flight is booked only if it departs at least this long after now.</summary>
    private static readonly TimeSpan FutureFlightMinimumLead = TimeSpan.FromHours(3);

    private static readonly (string First, string Gender)[] FirstNames =
    [
        ("Rashad", "Male"), ("Leyla", "Female"), ("Elmir", "Male"), ("Gunel", "Female"),
        ("Kamran", "Male"), ("Aysel", "Female"), ("Tural", "Male"), ("Nigar", "Female"),
        ("Fuad", "Male"), ("Sevda", "Female"), ("Orxan", "Male"), ("Lale", "Female")
    ];

    private static readonly string[] LastNames =
    [
        "Aliyev", "Mammadov", "Huseynov", "Gasimov", "Rustamli", "Ismayilov",
        "Babayev", "Quliyev", "Kerimov", "Agayev", "Hasanov", "Abbasov"
    ];

    private static readonly (int Rating, string Comment)[] ReviewTexts =
    [
        (5, "Uçuş vaxtında oldu, ekipaj çox mehriban idi."),
        (4, "Rahat oturacaqlar, yemək dadlı idi. Qeydiyyat bir az uzun çəkdi."),
        (5, "Bilet almaq çox asan oldu, hər şey aydın idi."),
        (4, "Yaxşı xidmət, baqaj tez gəldi."),
        (3, "Uçuş normal idi, amma təyyarədə bir az soyuq idi."),
        (5, "Ailəmlə uçduq, uşaqlara xüsusi diqqət göstərildi.")
    ];

    public static async Task SeedDemoBookingsAsync(
        AppDbContext context,
        ILogger? logger = null,
        IServiceProvider? serviceProvider = null,
        IConfiguration? configuration = null,
        TimeProvider? timeProvider = null)
    {
        var clock = timeProvider ?? serviceProvider?.GetService<TimeProvider>() ?? TimeProvider.System;
        var now = clock.GetUtcNow().UtcDateTime;

        // 1. Ensure or resolve a dedicated non-admin Customer user (never bind demo bookings to Admin)
        var demoUserId = await ResolveOrCreateDemoCustomerIdAsync(context, serviceProvider, configuration, logger, now);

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

        // 3. One flight per day: past days get landed copies of real routes, today and future days use the schedule
        var flights = await PrepareDemoFlightsAsync(context, now);
        if (flights.Count == 0)
        {
            logger?.LogWarning("DemoDataSeeder: No flights found. Ensure basic aviation data is seeded first.");
            return;
        }

        // 4. Seats per aircraft, minus seats already sold or blocked on each flight
        var aircraftIds = flights.Select(f => f.AircraftId).Distinct().ToList();
        var seatsByAircraft = (await context.Seats
                .Where(s => aircraftIds.Contains(s.AircraftId))
                .OrderBy(s => s.RowNumber).ThenBy(s => s.ColumnLetter)
                .ToListAsync())
            .GroupBy(s => s.AircraftId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var flightIds = flights.Select(f => f.Id).ToList();
        var takenSeats = (await context.Tickets
                .Where(t => flightIds.Contains(t.FlightId) && !t.IsCancelled)
                .Select(t => new { t.FlightId, t.SeatId })
                .Union(context.FlightSeatBlocks
                    .Where(b => flightIds.Contains(b.FlightId))
                    .Select(b => new { b.FlightId, b.SeatId }))
                .ToListAsync())
            .GroupBy(x => x.FlightId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.SeatId).ToHashSet());

        // 5. Unique identifiers that do not clash with existing rows
        var usedPnrs = (await context.Bookings.Select(b => b.PnrCode).ToListAsync()).ToHashSet(StringComparer.Ordinal);
        var usedPassports = (await context.Passengers
                .Where(p => p.PassportNumber.StartsWith(DemoPassportPrefix))
                .Select(p => p.PassportNumber)
                .ToListAsync())
            .Select(PassportNumberHelper.Normalize)
            .ToHashSet(StringComparer.Ordinal);
        var ticketSequence = await NextDemoTicketSequenceAsync(context);
        var passportSequence = 1;

        var random = new Random(42);
        var cancellationPolicy = new CancellationPolicyService();
        var newBookings = new List<Booking>();

        foreach (var flight in flights)
        {
            if (!seatsByAircraft.TryGetValue(flight.AircraftId, out var aircraftSeats))
            {
                continue;
            }

            if (!takenSeats.TryGetValue(flight.Id, out var flightTakenSeats))
            {
                flightTakenSeats = [];
                takenSeats[flight.Id] = flightTakenSeats;
            }

            bool isPastFlight = flight.DepartureTimeUtc <= now;
            int bookingsOnFlight = random.Next(1, 4);

            for (int b = 0; b < bookingsOnFlight; b++)
            {
                var freeSeats = aircraftSeats.Where(s => !flightTakenSeats.Contains(s.Id)).ToList();
                if (freeSeats.Count == 0)
                {
                    break;
                }

                int passengerCount = Math.Min(freeSeats.Count, random.Next(1, 3));
                var seats = freeSeats.Skip(random.Next(0, Math.Max(1, freeSeats.Count - passengerCount))).Take(passengerCount).ToList();

                var bookingDate = PickBookingDate(flight.DepartureTimeUtc, now, random);
                var pnr = NextPnr(random, usedPnrs);
                var lastName = LastNames[random.Next(LastNames.Length)];

                var booking = new Booking
                {
                    PnrCode = pnr,
                    UserId = demoUserId.Value,
                    Status = isPastFlight ? BookingStatus.Completed : BookingStatus.Confirmed,
                    ContactPhone = $"+99450{random.Next(2000000, 9999999)}",
                    CreatedAt = bookingDate
                };

                decimal total = 0m;
                for (int i = 0; i < seats.Count; i++)
                {
                    var seat = seats[i];
                    flightTakenSeats.Add(seat.Id);

                    var (firstName, gender) = FirstNames[random.Next(FirstNames.Length)];
                    var passport = NextPassport(ref passportSequence, usedPassports);
                    var passenger = new Passenger
                    {
                        FirstName = firstName,
                        LastName = gender == "Female" ? lastName + "a" : lastName,
                        PassportNumber = passport,
                        DateOfBirth = new DateTime(random.Next(1962, 2006), random.Next(1, 13), random.Next(1, 29), 0, 0, 0, DateTimeKind.Utc),
                        Gender = gender,
                        CreatedAt = bookingDate
                    };

                    if (i == 0)
                    {
                        booking.ContactEmail = $"{passenger.FirstName}.{passenger.LastName}.{pnr}@example.com".ToLowerInvariant();
                    }

                    var baggage = random.Next(10) < 7 ? AncillaryPricing.StandardOption : AncillaryPricing.OrderedBaggageOptions[random.Next(1, AncillaryPricing.OrderedBaggageOptions.Length)];
                    var meal = random.Next(10) < 6 ? AncillaryPricing.StandardOption : AncillaryPricing.OrderedMealOptions[random.Next(1, AncillaryPricing.OrderedMealOptions.Length)];
                    decimal basePrice = flight.BasePrice > 0 ? flight.BasePrice : 180m;
                    decimal multiplier = seat.BasePriceMultiplier > 0 ? seat.BasePriceMultiplier : 1m;
                    decimal price = Math.Round(basePrice * multiplier, 2) + AncillaryPricing.CalculateAncillaryFee(baggage, meal);
                    total += price;

                    booking.Tickets.Add(new Ticket
                    {
                        TicketNumber = $"{DemoTicketPrefix}{ticketSequence++}",
                        Booking = booking,
                        FlightId = flight.Id,
                        Passenger = passenger,
                        SeatId = seat.Id,
                        Price = price,
                        BaggageOption = baggage,
                        MealOption = meal,
                        CreatedAt = bookingDate
                    });
                }

                booking.TotalAmount = total;
                booking.Payment = new Payment
                {
                    Booking = booking,
                    Amount = total,
                    PaymentDate = bookingDate,
                    PaymentMethod = "CreditCard",
                    TransactionReference = $"{DemoTransactionPrefix}{pnr}",
                    Status = PaymentStatus.Success,
                    CreatedAt = bookingDate
                };

                // About one past booking in five was cancelled before departure, refunded by the real policy
                if (isPastFlight && random.Next(5) == 0)
                {
                    TryCancel(booking, flight.DepartureTimeUtc, now, random, cancellationPolicy);
                }

                newBookings.Add(booking);
            }
        }

        await context.Bookings.AddRangeAsync(newBookings);
        await context.SaveChangesAsync();

        int reviewCount = await SeedDemoReviewsAsync(context, newBookings, flights, now, random);

        logger?.LogInformation(
            "DemoDataSeeder seeded {BookingCount} bookings ({CancelledCount} cancelled) and {TicketCount} tickets on {FlightCount} flights, and {ReviewCount} reviews.",
            newBookings.Count,
            newBookings.Count(b => b.Status == BookingStatus.Cancelled),
            newBookings.Sum(b => b.Tickets.Count),
            flights.Count,
            reviewCount);
    }

    /// <summary>
    /// Returns one flight for each day from now - PastDays to now + FutureDays. Past days get Landed copies of
    /// existing routes (same flight number, aircraft, times of day and duration); today and future days use an
    /// existing scheduled flight departing at least 3 hours from now, or a Scheduled copy when the day has none.
    /// </summary>
    private static async Task<List<Flight>> PrepareDemoFlightsAsync(AppDbContext context, DateTime now)
    {
        var templates = await context.Flights
            .AsNoTracking()
            .Where(f => f.FlightNumber != LiveTrackingFlightNumber &&
                        f.Status != FlightStatus.Cancelled &&
                        f.ArrivalTimeUtc > f.DepartureTimeUtc)
            .OrderBy(f => f.DepartureTimeUtc).ThenBy(f => f.Id)
            .Take(60)
            .ToListAsync();

        if (templates.Count == 0)
        {
            return [];
        }

        var today = now.Date;
        var created = new List<Flight>();
        var lastArrivalByAircraft = new Dictionary<int, DateTime>();
        int templateIndex = 0;

        for (int day = -PastDays; day <= -1; day++)
        {
            var template = templates[templateIndex++ % templates.Count];
            var duration = template.ArrivalTimeUtc - template.DepartureTimeUtc;
            var departure = today.AddDays(day) + template.DepartureTimeUtc.TimeOfDay;

            // Landed means it arrived; one aircraft never flies two of these at once
            if (lastArrivalByAircraft.TryGetValue(template.AircraftId, out var lastArrival) && departure < lastArrival.AddHours(2))
            {
                departure = lastArrival.AddHours(2);
            }

            if (departure + duration > now.AddHours(-1))
            {
                continue;
            }

            lastArrivalByAircraft[template.AircraftId] = departure + duration;
            created.Add(CopyFlight(template, departure, FlightStatus.Landed));
        }

        var result = new List<Flight>(created);
        for (int day = 0; day <= FutureDays; day++)
        {
            var dayStart = today.AddDays(day);
            var dayEnd = dayStart.AddDays(1);
            var earliest = dayStart > now + FutureFlightMinimumLead ? dayStart : now + FutureFlightMinimumLead;
            if (earliest >= dayEnd)
            {
                continue;
            }

            var scheduled = await context.Flights
                .Where(f => f.FlightNumber != LiveTrackingFlightNumber &&
                            (f.Status == FlightStatus.Scheduled || f.Status == FlightStatus.Delayed) &&
                            f.DepartureTimeUtc >= earliest && f.DepartureTimeUtc < dayEnd)
                .OrderBy(f => f.DepartureTimeUtc).ThenBy(f => f.Id)
                .FirstOrDefaultAsync();

            if (scheduled != null)
            {
                result.Add(scheduled);
                continue;
            }

            var template = templates[templateIndex++ % templates.Count];
            var departure = dayStart + template.DepartureTimeUtc.TimeOfDay;
            if (departure < earliest)
            {
                departure = new DateTime(earliest.Year, earliest.Month, earliest.Day, earliest.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);
            }

            if (departure >= dayEnd)
            {
                continue;
            }

            var copy = CopyFlight(template, departure, FlightStatus.Scheduled);
            created.Add(copy);
            result.Add(copy);
        }

        if (created.Count > 0)
        {
            await context.Flights.AddRangeAsync(created);
            await context.SaveChangesAsync();
        }

        return result.OrderBy(f => f.DepartureTimeUtc).ToList();
    }

    private static Flight CopyFlight(Flight template, DateTime departureUtc, FlightStatus status) => new()
    {
        FlightNumber = template.FlightNumber,
        AirlineId = template.AirlineId,
        AircraftId = template.AircraftId,
        DepartureAirportId = template.DepartureAirportId,
        ArrivalAirportId = template.ArrivalAirportId,
        DepartureTimeUtc = DateTime.SpecifyKind(departureUtc, DateTimeKind.Utc),
        ArrivalTimeUtc = DateTime.SpecifyKind(departureUtc + (template.ArrivalTimeUtc - template.DepartureTimeUtc), DateTimeKind.Utc),
        BasePrice = template.BasePrice,
        Stops = template.Stops,
        Status = status,
        CreatedAt = DateTime.SpecifyKind(departureUtc.AddDays(-60), DateTimeKind.Utc)
    };

    /// <summary>A time 1-30 days before departure, and never later than now.</summary>
    private static DateTime PickBookingDate(DateTime departureUtc, DateTime now, Random random)
    {
        var earliest = departureUtc.AddDays(-30);
        var latest = departureUtc.AddDays(-1);
        if (latest > now.AddMinutes(-30))
        {
            latest = now.AddMinutes(-30);
        }

        var minutes = (int)Math.Max(0, (latest - earliest).TotalMinutes);
        return DateTime.SpecifyKind(earliest.AddMinutes(random.Next(0, minutes + 1)), DateTimeKind.Utc);
    }

    /// <summary>Cancels like CancelBookingCommandHandler: refund from the policy at the cancellation time.</summary>
    private static void TryCancel(Booking booking, DateTime departureUtc, DateTime now, Random random, CancellationPolicyService policy)
    {
        var latest = departureUtc.AddHours(-2) < now ? departureUtc.AddHours(-2) : now;
        var window = latest - booking.CreatedAt.AddHours(1);
        if (window <= TimeSpan.Zero)
        {
            return;
        }

        var cancelledAt = DateTime.SpecifyKind(
            booking.CreatedAt.AddHours(1).AddMinutes(random.Next(0, (int)window.TotalMinutes + 1)),
            DateTimeKind.Utc);
        var calculation = policy.CalculateRefund(booking.TotalAmount, departureUtc, cancelledAt);
        if (!calculation.CanCancel)
        {
            return;
        }

        booking.Status = BookingStatus.Cancelled;
        booking.RefundAmount = calculation.RefundAmount;
        booking.CancelledAtUtc = cancelledAt;
        booking.UpdatedAt = cancelledAt;
        foreach (var ticket in booking.Tickets)
        {
            ticket.IsCancelled = true;
            ticket.CancelledAtUtc = cancelledAt;
        }

        booking.Payment!.Status = PaymentStatus.Refunded;
        booking.Payment.UpdatedAt = cancelledAt;
    }

    /// <summary>A few approved reviews, only from Completed bookings, written after the flight landed.</summary>
    private static async Task<int> SeedDemoReviewsAsync(
        AppDbContext context,
        List<Booking> bookings,
        List<Flight> flights,
        DateTime now,
        Random random)
    {
        if (await context.Reviews.AnyAsync())
        {
            return 0;
        }

        var flightsById = flights.ToDictionary(f => f.Id);
        var reviews = new List<Review>();

        foreach (var booking in bookings
                     .Where(b => b.Status == BookingStatus.Completed)
                     .OrderByDescending(b => flightsById[b.Tickets.First().FlightId].DepartureTimeUtc))
        {
            if (reviews.Count == ReviewTexts.Length)
            {
                break;
            }

            var ticket = booking.Tickets.First();
            var flight = flightsById[ticket.FlightId];
            var createdAt = flight.ArrivalTimeUtc.AddHours(random.Next(2, 48));
            if (createdAt > now.AddHours(-1))
            {
                continue;
            }

            var (rating, comment) = ReviewTexts[reviews.Count];
            var moderatedAt = createdAt.AddHours(3) < now ? createdAt.AddHours(3) : now;
            reviews.Add(new Review
            {
                PassengerName = $"{ticket.Passenger.FirstName} {ticket.Passenger.LastName}",
                FlightNumber = flight.FlightNumber,
                Rating = rating,
                Comment = comment,
                Status = ReviewStatus.Approved,
                ModeratedAtUtc = moderatedAt,
                CreatedAt = createdAt
            });
        }

        if (reviews.Count > 0)
        {
            await context.Reviews.AddRangeAsync(reviews);
            await context.SaveChangesAsync();
        }

        return reviews.Count;
    }

    private static string NextPnr(Random random, HashSet<string> used)
    {
        while (true)
        {
            var chars = new char[PnrGenerator.PnrLength];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = PnrGenerator.AllowedCharacters[random.Next(PnrGenerator.AllowedCharacters.Length)];
            }

            var pnr = new string(chars);
            if (used.Add(pnr))
            {
                return pnr;
            }
        }
    }

    /// <summary>"DM0000001", "DM0000002"...: one passport per ticket, never one already in the database.</summary>
    private static string NextPassport(ref int sequence, HashSet<string> used)
    {
        while (true)
        {
            var passport = $"{DemoPassportPrefix}{sequence++:D7}";
            if (used.Add(PassportNumberHelper.Normalize(passport)))
            {
                return passport;
            }
        }
    }

    private static async Task<int> NextDemoTicketSequenceAsync(AppDbContext context)
    {
        var existing = await context.Tickets
            .Where(t => t.TicketNumber.StartsWith(DemoTicketPrefix))
            .Select(t => t.TicketNumber)
            .ToListAsync();

        int max = 5000;
        foreach (var number in existing)
        {
            if (int.TryParse(number[DemoTicketPrefix.Length..], out var value) && value >= max)
            {
                max = value + 1;
            }
        }

        return max;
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
        ILogger? logger,
        DateTime now)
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
                    CreatedAt = now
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
