using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightSeatMap;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Specifications;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class GetFlightSeatMapQueryHandlerTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static PricingService CreatePricingService()
        => new(new PricingSettings(), new FakeClock(FixedUtcNow));

    private static Flight CreateFlightWithSeats(int flightId = 1, int daysUntilDeparture = 10)
    {
        var azal = new Airline { Id = 1, Code = "J2", Name = "Azerbaijan Airlines (AZAL)" };
        var aircraft = new Aircraft { Id = 1, Model = "Airbus A320-200", TailNumber = "DEMO-A320-1", TotalSeats = 4, AirlineId = 1 };

        // 4 seats in row 1
        aircraft.Seats =
        [
            new Seat { Id = 101, AircraftId = 1, SeatNumber = "1A", RowNumber = 1, ColumnLetter = "A", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
            new Seat { Id = 102, AircraftId = 1, SeatNumber = "1C", RowNumber = 1, ColumnLetter = "C", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
            new Seat { Id = 103, AircraftId = 1, SeatNumber = "1D", RowNumber = 1, ColumnLetter = "D", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
            new Seat { Id = 104, AircraftId = 1, SeatNumber = "1F", RowNumber = 1, ColumnLetter = "F", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m }
        ];

        var flight = new Flight
        {
            Id = flightId,
            FlightNumber = "J2101",
            AirlineId = 1,
            Airline = azal,
            AircraftId = 1,
            Aircraft = aircraft,
            BasePrice = 100.00m,
            DepartureTimeUtc = FixedUtcNow.UtcDateTime.AddDays(daysUntilDeparture),
            ArrivalTimeUtc = FixedUtcNow.UtcDateTime.AddDays(daysUntilDeparture).AddHours(3),
            Status = FlightStatus.Scheduled
        };

        // Seat 102 is booked with Confirmed booking and male passenger
        var passenger = new Passenger { Id = 1, FirstName = "Ali", LastName = "Aliyev", Gender = "Male" };
        var booking = new Booking { Id = 1, UserId = Guid.NewGuid(), PnrCode = "ABC123", Status = BookingStatus.Confirmed, IsDeleted = false };
        flight.Tickets.Add(new Ticket { Id = 1, FlightId = flightId, SeatId = 102, IsCancelled = false, IsDeleted = false, Booking = booking, Passenger = passenger });

        return flight;
    }

    [Fact]
    public async Task Handle_ExistingFlight_CalculatesAccuratePricesAndOccupancy()
    {
        // Arrange
        var flight = CreateFlightWithSeats(1);
        var fakeRepo = new FakeFlightRepository(flight);
        var fakeUow = new FakeUnitOfWork(fakeRepo);
        var handler = new GetFlightSeatMapQueryHandler(fakeUow, CreatePricingService());

        // Act
        var result = await handler.Handle(new GetFlightSeatMapQuery(1), CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("J2101", result.Data.FlightNumber);
        Assert.Equal("Airbus A320-200", result.Data.AircraftModel);
        Assert.Equal(4, result.Data.TotalSeats);
        Assert.Equal(1, result.Data.OccupiedSeatsCount);
        Assert.Equal(3, result.Data.AvailableSeatsCount);

        // Check seat 1A (available, 100 * 2.0 = 200)
        var seat1A = result.Data.Rows[0].Seats.First(s => s.SeatNumber == "1A");
        Assert.Equal(SeatStatus.Available, seat1A.Status);
        Assert.False(seat1A.HeldByMe);
        Assert.Equal(200.00m, seat1A.Price);
        Assert.Null(seat1A.OccupantType);

        // Check seat 1C (occupied with Male occupant)
        var seat1C = result.Data.Rows[0].Seats.First(s => s.SeatNumber == "1C");
        Assert.Equal(SeatStatus.Occupied, seat1C.Status);
        Assert.False(seat1C.HeldByMe);
        Assert.Equal("Male", seat1C.OccupantType);

        // Contract assertions: SvgMap and FlightSeatDto/IsOccupied must be absent
        Assert.Null(typeof(AirlineReservation.Application.DTOs.Seat.SeatMapDto).GetProperty("SvgMap"));
        Assert.Null(typeof(AirlineReservation.Application.DTOs.Seat.SeatDto).GetProperty("IsOccupied"));
        Assert.Null(typeof(AirlineReservation.Application.DTOs.Seat.SeatMapDto).Assembly.GetType("AirlineReservation.Application.DTOs.Seat.FlightSeatDto"));
    }

    [Fact]
    public async Task Handle_NonExistingFlight_ThrowsNotFoundException()
    {
        // Arrange
        var fakeRepo = new FakeFlightRepository(null);
        var fakeUow = new FakeUnitOfWork(fakeRepo);
        var handler = new GetFlightSeatMapQueryHandler(fakeUow, CreatePricingService());

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetFlightSeatMapQuery(999), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WithinLastMinuteWindow_DelegatesWindowAndAisleFeesToPricingService()
    {
        var flight = CreateFlightWithSeats(flightId: 1, daysUntilDeparture: 2);
        var seat1A = flight.Aircraft!.Seats.Single(s => s.SeatNumber == "1A");
        var seat1C = flight.Aircraft.Seats.Single(s => s.SeatNumber == "1C");
        seat1A.IsWindow = true;
        seat1C.IsAisle = true;

        var fakeUow = new FakeUnitOfWork(new FakeFlightRepository(flight));
        var handler = new GetFlightSeatMapQueryHandler(fakeUow, CreatePricingService());

        var result = await handler.Handle(new GetFlightSeatMapQuery(1), CancellationToken.None);

        var seats = result.Data!.Rows.SelectMany(r => r.Seats).ToDictionary(s => s.SeatNumber);
        // (100 * 2.0 + 10) * 1.20 = 252.00
        Assert.Equal(252.00m, seats["1A"].Price);
        // (100 * 2.0 + 5) * 1.20 = 246.00
        Assert.Equal(246.00m, seats["1C"].Price);
    }

    #region Fakes

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public IFlightRepository Flights { get; }
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds { get; }

        public FakeUnitOfWork(IFlightRepository flightRepository, ISeatHoldRepository? seatHolds = null)
        {
            Flights = flightRepository;
            SeatHolds = seatHolds ?? new FakeSeatHoldRepository();
        }

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepository : IFlightRepository
    {
        private readonly Flight? _flight;

        public FakeFlightRepository(Flight? flight)
        {
            _flight = flight;
        }

        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default)
            => Task.FromResult(_flight?.Id == flightId ? _flight : null);

        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default)
        {
            if (_flight == null || _flight.Id != flightId)
            {
                return Task.FromResult<FlightSeatMapData?>(null);
            }

            var seats = (_flight.Aircraft?.Seats ?? [])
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
                .ToList();

            var occupied = _flight.Tickets
                .Where(TicketSpecifications.IsActiveCompiled)
                .Select(t => t.SeatId)
                .ToHashSet();

            // Like FlightRepository: only seats with a known passenger type get one
            var occupiedTypes = _flight.Tickets
                .Where(TicketSpecifications.IsActiveCompiled)
                .Where(t => t.Passenger != null && !string.IsNullOrEmpty(t.Passenger.Gender))
                .ToDictionary(t => t.SeatId, t => t.Passenger!.Gender);

            return Task.FromResult<FlightSeatMapData?>(new FlightSeatMapData(
                _flight.Id,
                _flight.FlightNumber,
                _flight.Airline?.Name ?? string.Empty,
                _flight.AircraftId,
                _flight.Aircraft?.Model ?? string.Empty,
                _flight.BasePrice,
                _flight.DepartureTimeUtc,
                _flight.Status,
                seats,
                occupied,
                OccupiedSeatPassengerTypes: occupiedTypes));
        }

        public Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<FlightDto>>([]);

        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Flight>>([]);

        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Flight>>([]);

        public Task<Flight?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(_flight);
        public Task<IReadOnlyList<Flight>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> FindAsync(Expression<Func<Flight, bool>> p, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<Flight?> FirstOrDefaultAsync(Expression<Func<Flight, bool>> p, CancellationToken ct = default) => Task.FromResult(_flight);
        public Task<bool> AnyAsync(Expression<Func<Flight, bool>> p, CancellationToken ct = default) => Task.FromResult(_flight != null);
        public void DeleteRange(IEnumerable<Flight> entities) { }
        public Task<Flight> AddAsync(Flight entity, CancellationToken ct = default) => Task.FromResult(entity);
        public Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken ct = default) => Task.CompletedTask;
        public void Update(Flight entity) { }
        public void Delete(Flight entity) { }
        public void SoftDelete(Flight entity) { }
        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => Task.FromResult(_flight != null);
        public Task<int> CountAsync(Expression<Func<Flight, bool>>? p = null, CancellationToken ct = default) => Task.FromResult(_flight != null ? 1 : 0);
    }

    private sealed class FakeSeatHoldRepository : ISeatHoldRepository
    {
        private readonly IReadOnlyList<SeatHold> _holds;

        public FakeSeatHoldRepository(IEnumerable<SeatHold>? holds = null)
        {
            _holds = holds?.ToList() ?? new List<SeatHold>();
        }

        public Task<IReadOnlyList<SeatHold>> GetActiveHoldsByFlightIdAsync(int flightId, DateTime utcNow, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<SeatHold>>(_holds.Where(h => h.FlightId == flightId && h.ExpiresAtUtc > utcNow).ToList());

        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsForFlightAsync(int flightId, Guid userId, DateTime utcNow, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<SeatHold>>(_holds.Where(h => h.FlightId == flightId && h.UserId == userId && h.ExpiresAtUtc > utcNow).ToList());

        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsAsync(Guid userId, DateTime utcNow, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<SeatHold>>(_holds.Where(h => h.UserId == userId && h.ExpiresAtUtc > utcNow).ToList());

        public Task<IReadOnlySet<int>> GetActiveHeldSeatIdsForFlightAsync(int flightId, DateTime utcNow, CancellationToken ct = default)
            => Task.FromResult<IReadOnlySet<int>>(_holds.Where(h => h.FlightId == flightId && h.ExpiresAtUtc > utcNow).Select(h => h.SeatId).ToHashSet());

        public Task<int> ReleaseUserHoldsForFlightAsync(int flightId, Guid userId, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> ReleaseOtherFlightHoldsForUserAsync(int currentFlightId, Guid userId, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> DeleteExpiredHoldsForSeatsAsync(int flightId, IReadOnlyCollection<int> seatIds, DateTime utcNow, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> DeleteAllExpiredHoldsAsync(DateTime utcNow, CancellationToken ct = default) => Task.FromResult(0);
        public Task AddRangeAsync(IEnumerable<SeatHold> holds, CancellationToken ct = default) => Task.CompletedTask;
    }

    #endregion

    [Fact]
    public async Task Handle_OccupiedSeatWithoutPassengerType_HasNoOccupantType()
    {
        // Seat 102 is occupied, but its passenger has no gender: no invented type (102 % 3 used to give "Child")
        var flight = CreateFlightWithSeats(1);
        flight.Tickets.Single(t => t.SeatId == 102).Passenger!.Gender = string.Empty;
        var handler = new GetFlightSeatMapQueryHandler(new FakeUnitOfWork(new FakeFlightRepository(flight)), CreatePricingService());

        var result = await handler.Handle(new GetFlightSeatMapQuery(1), CancellationToken.None);

        var seat1C = result.Data!.Rows[0].Seats.First(s => s.SeatNumber == "1C");
        Assert.Equal(SeatStatus.Occupied, seat1C.Status);
        Assert.Null(seat1C.OccupantType);
    }
}
