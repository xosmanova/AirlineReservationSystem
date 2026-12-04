using AirlineReservation.Domain.Specifications;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Airline;
using AirlineReservation.Application.DTOs.Airport;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Tracking;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace AirlineReservation.Infrastructure.Repositories;

/// <summary>
/// Specialized repository implementation for Flight operations.
/// Utilizes composite index IX_Flights_DepartureAirportId_ArrivalAirportId_DepartureTimeUtc.
/// Uses optimized correlated subquery and projection to avoid memory overhead and N+1 queries.
/// </summary>
public class FlightRepository : GenericRepository<Flight>, IFlightRepository
{
    private static readonly FlightStatus[] SellableStatuses = [FlightStatus.Scheduled, FlightStatus.Delayed];

    public FlightRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(
        int departureAirportId,
        int arrivalAirportId,
        DateTime startUtc,
        DateTime endUtc,
        DateTime nowUtc,
        int passengersCount = 1,
        int? airlineId = null,
        int? maxStops = null,
        CancellationToken cancellationToken = default)
    {
        // Base query with sargable filters, sellable statuses (Scheduled + Delayed), and future departure
        var baseQuery = _dbSet
            .Where(f => f.DepartureAirportId == departureAirportId
                        && f.ArrivalAirportId == arrivalAirportId
                        && f.DepartureTimeUtc >= startUtc
                        && f.DepartureTimeUtc < endUtc
                        && f.DepartureTimeUtc > nowUtc
                        && SellableStatuses.Contains(f.Status));

        // Optional filter: Airline ID
        if (airlineId.HasValue && airlineId.Value > 0)
        {
            baseQuery = baseQuery.Where(f => f.AirlineId == airlineId.Value);
        }

        // Optional filter: Max stops (0 = direct only, 1 = up to 1 stop)
        if (maxStops.HasValue && maxStops.Value >= 0)
        {
            baseQuery = baseQuery.Where(f => f.Stops <= maxStops.Value);
        }

        // Correlated subquery in SQL: AvailableSeats = TotalSeats - active tickets - active blocked seats
        // Applied BEFORE OFFSET/FETCH in SQL
        if (passengersCount > 0)
        {
            baseQuery = baseQuery.Where(f =>
                (f.Aircraft.TotalSeats -
                 f.Tickets.AsQueryable().Count(TicketSpecifications.IsActive) -
                 f.SeatBlocks.AsQueryable().Count(b => !b.IsDeleted)) >= passengersCount);
        }

        // Price filter, sort and paging happen in SearchFlightsQueryHandler on the starting price
        // computed by PricingService; one route on one day is a small set.
        var orderedQuery = baseQuery.OrderBy(f => f.DepartureTimeUtc).ThenBy(f => f.Id);

        // Projected data query with AsNoTracking (no Ticket entity tracking, zero N+1)
        return await orderedQuery
            .Select(f => new FlightDto
            {
                Id = f.Id,
                FlightNumber = f.FlightNumber,
                AirlineId = f.AirlineId,
                Airline = f.Airline != null ? new AirlineDto
                {
                    Id = f.Airline.Id,
                    Code = f.Airline.Code,
                    Name = f.Airline.Name,
                    LogoUrl = f.Airline.LogoUrl
                } : null,
                AircraftId = f.AircraftId,
                AircraftModel = f.Aircraft != null ? f.Aircraft.Model : string.Empty,
                TotalSeats = f.Aircraft != null ? f.Aircraft.TotalSeats : 0,
                AvailableSeatsCount = (f.Aircraft != null ? f.Aircraft.TotalSeats : 0) -
                    f.Tickets.AsQueryable().Count(TicketSpecifications.IsActive) -
                    f.SeatBlocks.AsQueryable().Count(b => !b.IsDeleted),
                DepartureAirportId = f.DepartureAirportId,
                DepartureAirport = f.DepartureAirport != null ? new AirportDto
                {
                    Id = f.DepartureAirport.Id,
                    IataCode = f.DepartureAirport.IataCode,
                    Name = f.DepartureAirport.Name,
                    City = f.DepartureAirport.City,
                    Country = f.DepartureAirport.Country,
                    Timezone = f.DepartureAirport.TimeZone,
                    Latitude = f.DepartureAirport.Latitude,
                    Longitude = f.DepartureAirport.Longitude
                } : null,
                ArrivalAirportId = f.ArrivalAirportId,
                ArrivalAirport = f.ArrivalAirport != null ? new AirportDto
                {
                    Id = f.ArrivalAirport.Id,
                    IataCode = f.ArrivalAirport.IataCode,
                    Name = f.ArrivalAirport.Name,
                    City = f.ArrivalAirport.City,
                    Country = f.ArrivalAirport.Country,
                    Timezone = f.ArrivalAirport.TimeZone,
                    Latitude = f.ArrivalAirport.Latitude,
                    Longitude = f.ArrivalAirport.Longitude
                } : null,
                DepartureTimeUtc = f.DepartureTimeUtc,
                ArrivalTimeUtc = f.ArrivalTimeUtc,
                Stops = f.Stops,
                BasePrice = f.BasePrice,
                Status = f.Status
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(f => f.Airline)
            .Include(f => f.Aircraft)
                .ThenInclude(a => a.Seats)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.Tickets)
                .ThenInclude(t => t.Seat)
            .Include(f => f.Tickets)
                .ThenInclude(t => t.Booking)
            .Include(f => f.Tickets)
                .ThenInclude(t => t.Passenger)
            .Include(f => f.SeatBlocks)
            .FirstOrDefaultAsync(f => f.Id == flightId, cancellationToken);
    }

    public async Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default)
    {
        // SQL Command 1: Project flight header and aircraft seats via Select + AsNoTracking (no Include)
        var flightData = await _dbSet
            .AsNoTracking()
            .Where(f => f.Id == flightId)
            .Select(f => new
            {
                f.Id,
                f.FlightNumber,
                AirlineName = f.Airline != null ? f.Airline.Name : string.Empty,
                f.AircraftId,
                AircraftModel = f.Aircraft != null ? f.Aircraft.Model : string.Empty,
                f.BasePrice,
                f.DepartureTimeUtc,
                f.ArrivalTimeUtc,
                f.Status,
                Seats = f.Aircraft!.Seats
                    .OrderBy(s => s.RowNumber)
                    .ThenBy(s => s.ColumnLetter)
                    .Select(s => new SeatMapSeatItem(
                        s.Id,
                        s.AircraftId,
                        s.SeatNumber,
                        s.RowNumber,
                        s.ColumnLetter,
                        s.SeatClass,
                        s.BasePriceMultiplier,
                        s.IsWindow,
                        s.IsAisle,
                        s.IsExitRow))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (flightData == null)
        {
            return null;
        }

        // SQL Command 2: Active occupied seat tickets with passenger metadata
        var activeOccupiedTickets = await _context.Tickets
            .AsNoTracking()
            .Where(t => t.FlightId == flightId)
            .Where(TicketSpecifications.IsActive)
            .Select(t => new
            {
                t.SeatId,
                Gender = t.Passenger != null ? t.Passenger.Gender : "",
                DateOfBirth = t.Passenger != null ? t.Passenger.DateOfBirth : DateTime.MinValue
            })
            .ToListAsync(cancellationToken);

        var occupiedSeatIds = activeOccupiedTickets.Select(t => t.SeatId).Distinct().ToHashSet();

        var occupiedPassengerTypes = new Dictionary<int, string>();
        var currentYear = DateTime.UtcNow.Year;
        foreach (var ticket in activeOccupiedTickets)
        {
            if (!occupiedPassengerTypes.ContainsKey(ticket.SeatId))
            {
                // Only real passenger data: unknown date of birth is not treated as an adult age,
                // and an unknown or "Other" gender gets no type (no occupant icon)
                string? occupantType = null;
                var hasDateOfBirth = ticket.DateOfBirth != DateTime.MinValue;
                if ((hasDateOfBirth && currentYear - ticket.DateOfBirth.Year < 12)
                    || string.Equals(ticket.Gender, "Child", StringComparison.OrdinalIgnoreCase))
                {
                    occupantType = "Child";
                }
                else if (string.Equals(ticket.Gender, "Female", StringComparison.OrdinalIgnoreCase))
                {
                    occupantType = "Female";
                }
                else if (string.Equals(ticket.Gender, "Male", StringComparison.OrdinalIgnoreCase))
                {
                    occupantType = "Male";
                }

                if (occupantType is not null)
                {
                    occupiedPassengerTypes[ticket.SeatId] = occupantType;
                }
            }
        }

        // SQL Command 3: Active blocked seat IDs for this flight
        var blockedSeatIds = await _context.FlightSeatBlocks
            .AsNoTracking()
            .Where(b => b.FlightId == flightId && !b.IsDeleted)
            .Select(b => b.SeatId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return new FlightSeatMapData(
            flightData.Id,
            flightData.FlightNumber,
            flightData.AirlineName,
            flightData.AircraftId,
            flightData.AircraftModel,
            flightData.BasePrice,
            flightData.DepartureTimeUtc,
            flightData.Status,
            flightData.Seats,
            occupiedSeatIds,
            blockedSeatIds.ToHashSet(),
            occupiedPassengerTypes,
            flightData.ArrivalTimeUtc);
    }

    public async Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _dbSet
            .Include(f => f.Airline)
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Where(f => f.DepartureTimeUtc >= now && SellableStatuses.Contains(f.Status))
            .OrderBy(f => f.DepartureTimeUtc)
            .Take(count)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(f => f.Airline)
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TrackableFlightDto>> GetTrackableFlightsAsync(
        DateTime departsBeforeUtc,
        DateTime arrivesAfterUtc,
        int? includeFlightId,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(f =>
                (f.Status != FlightStatus.Cancelled
                 && f.DepartureTimeUtc <= departsBeforeUtc
                 && f.ArrivalTimeUtc >= arrivesAfterUtc)
                || (includeFlightId != null && f.Id == includeFlightId))
            .OrderBy(f => f.DepartureTimeUtc)
            .ThenBy(f => f.Id)
            .Take(maxCount)
            .Select(f => new TrackableFlightDto(
                f.Id,
                f.FlightNumber,
                f.DepartureAirport.IataCode,
                f.ArrivalAirport.IataCode,
                f.DepartureTimeUtc,
                f.ArrivalTimeUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Flight> Items, int TotalCount)> GetAdminFlightsPageAsync(
        AdminFlightFilter filter,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(f =>
                f.FlightNumber.Contains(term) ||
                f.Airline.Name.Contains(term) ||
                f.DepartureAirport.City.Contains(term) ||
                f.ArrivalAirport.City.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.OriginIata))
        {
            var origin = filter.OriginIata.Trim();
            query = query.Where(f => f.DepartureAirport.IataCode == origin);
        }

        if (!string.IsNullOrWhiteSpace(filter.DestinationIata))
        {
            var destination = filter.DestinationIata.Trim();
            query = query.Where(f => f.ArrivalAirport.IataCode == destination);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(f => f.Status == filter.Status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Upcoming first (soonest first), then past (most recent first); same order the admin used in memory
        var items = await query
            .OrderBy(f => f.DepartureTimeUtc >= nowUtc ? 0 : 1)
            .ThenBy(f => f.DepartureTimeUtc >= nowUtc ? f.DepartureTimeUtc : DateTime.MaxValue)
            .ThenByDescending(f => f.DepartureTimeUtc < nowUtc ? f.DepartureTimeUtc : DateTime.MinValue)
            .ThenBy(f => f.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Include(f => f.Airline)
            .Include(f => f.Aircraft)
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> HasActiveTicketsAsync(int flightId, CancellationToken cancellationToken = default)
    {
        return await _context.Tickets
            .AsNoTracking()
            .Where(TicketSpecifications.IsActive)
            .AnyAsync(t => t.FlightId == flightId, cancellationToken);
    }

    public async Task<int> TryChangeStatusAtomicAsync(int flightId, FlightStatus expectedStatus, FlightStatus newStatus, DateTime updatedAtUtc, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(f => f.Id == flightId && f.Status == expectedStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.Status, newStatus)
                .SetProperty(f => f.UpdatedAt, (DateTime?)updatedAtUtc),
                cancellationToken);
    }

    public async Task<Flight?> GetConflictingFlightAsync(
        int aircraftId,
        DateTime departureTimeUtc,
        DateTime arrivalTimeUtc,
        int? excludeFlightId = null,
        TimeSpan? turnaroundBuffer = null,
        CancellationToken cancellationToken = default)
    {
        var buffer = turnaroundBuffer ?? TimeSpan.FromMinutes(30);
        var windowStart = departureTimeUtc.Subtract(buffer);
        var windowEnd = arrivalTimeUtc.Add(buffer);

        var query = _dbSet
            .Include(f => f.Aircraft)
            .Where(f => f.AircraftId == aircraftId && !f.IsDeleted && f.Status != FlightStatus.Cancelled);

        if (excludeFlightId.HasValue)
        {
            query = query.Where(f => f.Id != excludeFlightId.Value);
        }

        return await query
            .Where(f => f.DepartureTimeUtc < windowEnd && f.ArrivalTimeUtc > windowStart)
            .OrderBy(f => f.DepartureTimeUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default)
    {
        var flights = await _dbSet
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Where(f => !f.IsDeleted && f.Status != FlightStatus.Cancelled)
            .ToListAsync(cancellationToken);

        return flights
            .GroupBy(f => new { f.DepartureAirportId, f.ArrivalAirportId })
            .Select(g =>
            {
                var first = g.First();
                return new FlightRouteSummaryDto(
                    DepartureAirportId: g.Key.DepartureAirportId,
                    DepartureAirportIata: first.DepartureAirport?.IataCode ?? string.Empty,
                    DepartureCity: first.DepartureAirport?.City ?? string.Empty,
                    DepartureAirportName: first.DepartureAirport?.Name ?? string.Empty,
                    ArrivalAirportId: g.Key.ArrivalAirportId,
                    ArrivalAirportIata: first.ArrivalAirport?.IataCode ?? string.Empty,
                    ArrivalCity: first.ArrivalAirport?.City ?? string.Empty,
                    ArrivalAirportName: first.ArrivalAirport?.Name ?? string.Empty,
                    FlightCount: g.Count(),
                    AveragePrice: Math.Round(g.Average(f => f.BasePrice), 2),
                    MinPrice: g.Min(f => f.BasePrice),
                    MaxPrice: g.Max(f => f.BasePrice)
                );
            })
            .OrderByDescending(r => r.FlightCount)
            .ToList();
    }

    public async Task<IReadOnlyList<Flight>> GetUpcomingFlightsByBasePriceAsync(
        DateTime nowUtc,
        DateTime untilUtc,
        int skip,
        int take,
        IReadOnlyCollection<int>? departureAirportIds = null,
        IReadOnlyCollection<int>? arrivalAirportIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .AsNoTracking()
            .Include(f => f.DepartureAirport)
            .Include(f => f.ArrivalAirport)
            .Include(f => f.Airline)
            .Include(f => f.Aircraft)
            .Where(f => !f.IsDeleted
                        && f.Status == FlightStatus.Scheduled
                        && f.DepartureTimeUtc > nowUtc
                        && f.DepartureTimeUtc <= untilUtc
                        && (f.Aircraft.TotalSeats
                            - f.Tickets.AsQueryable().Count(TicketSpecifications.IsActive)
                            - f.SeatBlocks.AsQueryable().Count(b => !b.IsDeleted)
                            - _context.SeatHolds.Count(h => h.FlightId == f.Id && h.ExpiresAtUtc > nowUtc)) >= 1);

        if (departureAirportIds is { Count: > 0 })
        {
            query = query.Where(f => departureAirportIds.Contains(f.DepartureAirportId));
        }

        if (arrivalAirportIds is { Count: > 0 })
        {
            query = query.Where(f => arrivalAirportIds.Contains(f.ArrivalAirportId));
        }

        return await query
            .OrderBy(f => f.BasePrice)
            .ThenBy(f => f.DepartureTimeUtc)
            .ThenBy(f => f.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<FlightCateringSummaryData?> GetFlightCateringSummaryAsync(
        int flightId,
        CancellationToken cancellationToken = default)
    {
        var flight = await _dbSet
            .AsNoTracking()
            .Where(f => f.Id == flightId && !f.IsDeleted)
            .Select(f => new { f.Id, f.FlightNumber })
            .FirstOrDefaultAsync(cancellationToken);

        if (flight is null)
        {
            return null;
        }

        var activeTickets = _context.Tickets
            .AsNoTracking()
            .Where(t => t.FlightId == flightId)
            .Where(TicketSpecifications.IsActive);

        var mealCounts = await activeTickets
            .GroupBy(t => t.MealOption)
            .Select(g => new FlightOptionCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var baggageCounts = await activeTickets
            .GroupBy(t => t.BaggageOption)
            .Select(g => new FlightOptionCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return new FlightCateringSummaryData(flight.Id, flight.FlightNumber, mealCounts, baggageCounts);
    }
}
