using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Specifications;
using AirlineReservation.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace AirlineReservation.Infrastructure.Repositories;

/// <summary>
/// Specialized repository implementation for Booking operations.
/// </summary>
public class BookingRepository : GenericRepository<Booking>, IBookingRepository
{
    public BookingRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Aircraft)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .Where(b => b.Id == id);

        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default)
    {
        var normalizedPnr = pnrCode.Trim().ToUpper();

        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Aircraft)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .FirstOrDefaultAsync(b => b.PnrCode.ToUpper() == normalizedPnr, cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Aircraft)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default)
    {
        var normalizedPnr = pnrCode.Trim().ToUpper();
        return await _dbSet.AnyAsync(b => b.PnrCode.ToUpper() == normalizedPnr, cancellationToken);
    }

    public async Task<ActivePassportFlightConflict?> FindConflictingActiveTicketAsync(
        int targetFlightId,
        IReadOnlyCollection<string> normalizedPassports,
        DateTime windowStartUtc,
        DateTime windowEndUtc,
        CancellationToken cancellationToken = default)
    {
        if (normalizedPassports.Count == 0)
        {
            return null;
        }

        // Database-side TOP(1) / EXISTS projection without materializing Ticket entities.
        // Reuses TicketSpecifications.IsActive and restricts bookings to Confirmed or Completed.
        return await _context.Tickets
            .AsNoTracking()
            .Where(TicketSpecifications.IsActive)
            .Where(t =>
                t.Booking.Status == BookingStatus.Confirmed ||
                t.Booking.Status == BookingStatus.Completed)
            .Where(t => t.Passenger != null && normalizedPassports.Contains(
                t.Passenger.PassportNumber
                    .Trim()
                    .Replace(" ", string.Empty)
                    .Replace("-", string.Empty)
                    .ToUpper()))
            .Where(t => t.Flight != null && (
                t.FlightId == targetFlightId ||
                (t.Flight.DepartureTimeUtc < windowEndUtc && windowStartUtc < t.Flight.ArrivalTimeUtc)))
            .Select(t => new ActivePassportFlightConflict(
                t.Passenger.PassportNumber,
                t.Flight.FlightNumber,
                t.Flight.DepartureTimeUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> CancelBookingAtomicAsync(
        int bookingId,
        decimal refundAmount,
        DateTime cancelledAtUtc,
        CancellationToken cancellationToken = default)
    {
        return await _context.Bookings
            .Where(b => b.Id == bookingId && b.Status != Domain.Enums.BookingStatus.Cancelled)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, Domain.Enums.BookingStatus.Cancelled)
                .SetProperty(b => b.RefundAmount, refundAmount)
                .SetProperty(b => b.CancelledAtUtc, cancelledAtUtc),
                cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> GetActiveBookingsByFlightIdAsync(int flightId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
            .Where(b => b.Status != Domain.Enums.BookingStatus.Cancelled && b.Tickets.Any(t => t.FlightId == flightId && !t.IsCancelled))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Booking>> GetAdminBookingsAsync(
        string? search,
        string? status,
        DateTime? fromDate,
        DateTime? toDate,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(b => b.Payment)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.DepartureAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.ArrivalAirport)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Airline)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Flight)
                    .ThenInclude(f => f.Aircraft)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Passenger)
            .Include(b => b.Tickets)
                .ThenInclude(t => t.Seat)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b =>
                b.PnrCode.Contains(term) ||
                b.ContactEmail.Contains(term) ||
                b.Tickets.Any(t => t.Passenger.LastName.Contains(term) || t.Passenger.FirstName.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(b => b.Status == parsedStatus);
        }

        if (fromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
            query = query.Where(b => b.CreatedAt >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            query = query.Where(b => b.CreatedAt <= toUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return new PagedResult<Booking>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var todayStartUtc = nowUtc.Date;
        var todayEndUtc = todayStartUtc.AddDays(1);

        // 1. Today's flights count
        var todayFlightsCount = await _context.Flights
            .CountAsync(f => f.DepartureTimeUtc >= todayStartUtc && f.DepartureTimeUtc < todayEndUtc && f.Status != FlightStatus.Cancelled, cancellationToken);

        // 2. Base queries for date range filtering
        var bookingsQuery = _context.Bookings.AsQueryable();
        var ticketsQuery = _context.Tickets
            .Include(t => t.Booking)
            .Include(t => t.Flight)
                .ThenInclude(f => f.DepartureAirport)
            .Include(t => t.Flight)
                .ThenInclude(f => f.ArrivalAirport)
            .AsQueryable();

        if (fromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
            bookingsQuery = bookingsQuery.Where(b => b.CreatedAt >= fromUtc);
            ticketsQuery = ticketsQuery.Where(t => t.CreatedAt >= fromUtc);
        }

        if (toDate.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
            bookingsQuery = bookingsQuery.Where(b => b.CreatedAt <= toUtc);
            ticketsQuery = ticketsQuery.Where(t => t.CreatedAt <= toUtc);
        }

        // Active tickets (not cancelled, booking not cancelled, not soft deleted)
        var activeTicketsQuery = ticketsQuery.Where(t =>
            !t.IsCancelled &&
            !t.IsDeleted &&
            t.Booking.Status != BookingStatus.Cancelled);

        // 3. KPI counts
        var totalBookingsCount = await bookingsQuery.CountAsync(cancellationToken);
        var cancelledBookingsCount = await bookingsQuery.CountAsync(b => b.Status == BookingStatus.Cancelled, cancellationToken);
        var totalTicketsSold = await activeTicketsQuery.CountAsync(cancellationToken);
        var totalRevenue = await activeTicketsQuery.SumAsync(t => (decimal?)t.Price, cancellationToken) ?? 0m;

        var cancellationRate = totalBookingsCount > 0
            ? Math.Round((decimal)cancelledBookingsCount / totalBookingsCount * 100m, 2)
            : 0m;

        var averageTicketPrice = totalTicketsSold > 0
            ? Math.Round(totalRevenue / totalTicketsSold, 2)
            : 0m;

        // 4. Exact occupancy calculation from scheduled flights
        var occupancyPercentage = 0m;
        var flightCapacities = await _context.Flights
            .Where(f => f.Status != FlightStatus.Cancelled)
            .Select(f => new
            {
                TotalSeats = f.Aircraft.Seats.Count,
                BookedSeats = f.Tickets.Count(t => !t.IsCancelled && !t.IsDeleted && t.Booking.Status != BookingStatus.Cancelled)
            })
            .ToListAsync(cancellationToken);

        if (flightCapacities.Count > 0)
        {
            var sumCapacity = flightCapacities.Sum(f => f.TotalSeats);
            var sumBooked = flightCapacities.Sum(f => f.BookedSeats);
            occupancyPercentage = sumCapacity > 0
                ? Math.Round((decimal)sumBooked / sumCapacity * 100m, 2)
                : 0m;
        }

        // 5. Popular routes (GroupBy on DB side)
        var topRoutes = await activeTicketsQuery
            .Where(t => t.Flight != null && t.Flight.DepartureAirport != null && t.Flight.ArrivalAirport != null)
            .GroupBy(t => new
            {
                DepIata = t.Flight.DepartureAirport.IataCode,
                ArrIata = t.Flight.ArrivalAirport.IataCode,
                DepCity = t.Flight.DepartureAirport.City,
                ArrCity = t.Flight.ArrivalAirport.City
            })
            .Select(g => new PopularRouteStatDto
            {
                DepartureAirportIata = g.Key.DepIata,
                ArrivalAirportIata = g.Key.ArrIata,
                RouteName = g.Key.DepIata + " ➔ " + g.Key.ArrIata,
                RouteDescription = g.Key.DepCity + " ➔ " + g.Key.ArrCity,
                TicketsSold = g.Count(),
                TotalRevenue = g.Sum(t => t.Price)
            })
            .OrderByDescending(r => r.TicketsSold)
            .Take(5)
            .ToListAsync(cancellationToken);

        // 6. Daily revenue trends (grouped by date)
        var dailyRaw = await activeTicketsQuery
            .GroupBy(t => t.CreatedAt.Date)
            .Select(g => new
            {
                Date = g.Key,
                Revenue = g.Sum(t => t.Price),
                TicketCount = g.Count()
            })
            .OrderBy(g => g.Date)
            .ToListAsync(cancellationToken);

        var dailyRevenues = dailyRaw.Select(d => new DailyRevenueStatDto
        {
            Date = d.Date.ToString("yyyy-MM-dd"),
            Revenue = d.Revenue,
            TicketCount = d.TicketCount
        }).ToList();

        // 7. Recent flight occupancies (last 8 scheduled/active flights)
        var recentFlights = await _context.Flights
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.Aircraft)
                .ThenInclude(a => a.Seats)
            .Include(f => f.Tickets)
                .ThenInclude(t => t.Booking)
            .OrderByDescending(f => f.DepartureTimeUtc)
            .Take(8)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var flightOccupancies = recentFlights.Select(f =>
        {
            var totalSeats = f.Aircraft?.Seats?.Count ?? 0;
            var bookedSeats = f.Tickets.Count(t => !t.IsCancelled && !t.IsDeleted && t.Booking?.Status != BookingStatus.Cancelled);
            var pct = totalSeats > 0 ? Math.Round((decimal)bookedSeats / totalSeats * 100m, 1) : 0m;

            return new FlightOccupancyStatDto
            {
                FlightId = f.Id,
                FlightNumber = f.FlightNumber,
                Route = $"{f.DepartureAirport?.IataCode} ➔ {f.ArrivalAirport?.IataCode}",
                DepartureTimeUtc = f.DepartureTimeUtc,
                TotalSeats = totalSeats,
                BookedSeats = bookedSeats,
                OccupancyPercentage = pct,
                Status = f.Status.ToString()
            };
        }).ToList();

        return new DashboardStatsDto
        {
            TodayFlightsCount = todayFlightsCount,
            TotalTicketsSold = totalTicketsSold,
            TotalRevenue = totalRevenue,
            OccupancyPercentage = occupancyPercentage,
            CancellationRate = cancellationRate,
            AverageTicketPrice = averageTicketPrice,
            TotalBookingsCount = totalBookingsCount,
            CancelledBookingsCount = cancelledBookingsCount,
            TopRoutes = topRoutes,
            DailyRevenues = dailyRevenues,
            FlightOccupancies = flightOccupancies
        };
    }
}
