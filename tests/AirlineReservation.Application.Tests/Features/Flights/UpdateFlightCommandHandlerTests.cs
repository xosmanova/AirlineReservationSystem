using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class UpdateFlightCommandHandlerTests
{
    // Fixed reference date; "now" (for hold expiry) is one day before the flights
    private static readonly DateTime BaseUtc = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private readonly AirlineMappingProfile _mapper = new();

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private UpdateFlightCommandHandler CreateHandler(FakeUnitOfWork uow) =>
        new(uow, _mapper, new FakeClock(new DateTimeOffset(BaseUtc)));

    private static Flight CreateFlight(FlightStatus status = FlightStatus.Scheduled) => new()
    {
        Id = 10,
        FlightNumber = "J2-101",
        AirlineId = 1,
        AircraftId = 1,
        DepartureAirportId = 1,
        ArrivalAirportId = 2,
        DepartureTimeUtc = BaseUtc.AddDays(1),
        ArrivalTimeUtc = BaseUtc.AddDays(1).AddHours(3),
        BasePrice = 150m,
        Status = status,
        Airline = new Airline { Id = 1, Name = "AZAL", Code = "J2" },
        Aircraft = new Aircraft { Id = 1, Model = "Airbus A320", TotalSeats = 180 },
        DepartureAirport = new Airport { Id = 1, City = "Baku", IataCode = "GYD" },
        ArrivalAirport = new Airport { Id = 2, City = "Istanbul", IataCode = "IST" }
    };

    private static UpdateFlightCommand CreateCommand(int aircraftId = 1, decimal basePrice = 180m) => new(
        Id: 10,
        AircraftId: aircraftId,
        DepartureTimeUtc: BaseUtc.AddDays(2),
        ArrivalTimeUtc: BaseUtc.AddDays(2).AddHours(3),
        BasePrice: basePrice);

    [Fact]
    public async Task Handle_WhenValidAndNoConflict_UpdatesFlightSuccessfully()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight() };
        var handler = CreateHandler(fakeUow);
        var command = CreateCommand();

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(180m, fakeUow.ExistingFlight.BasePrice);
        Assert.Equal(command.DepartureTimeUtc, fakeUow.ExistingFlight.DepartureTimeUtc);
    }

    [Fact]
    public async Task Handle_WhenConflictWithAnotherFlight_ThrowsConflictException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork
        {
            ExistingFlight = CreateFlight(),
            ConflictingFlightToReturn = new Flight
            {
                Id = 20,
                FlightNumber = "TK-400",
                AircraftId = 1,
                DepartureTimeUtc = BaseUtc.AddDays(2).AddHours(1),
                ArrivalTimeUtc = BaseUtc.AddDays(2).AddHours(4),
                Status = FlightStatus.Scheduled
            }
        };
        var handler = CreateHandler(fakeUow);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Contains("Təyyarə cədvəl toqquşması", ex.Message);
        Assert.Contains("TK-400", ex.Message);
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Delayed)]
    public async Task Handle_NeverChangesFlightStatus(FlightStatus currentStatus)
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight(currentStatus) };
        var handler = CreateHandler(fakeUow);

        // Act
        var result = await handler.Handle(CreateCommand(), CancellationToken.None);

        // Assert: schedule changed, status untouched (no hidden cancellation without refunds)
        Assert.True(result.Success);
        Assert.Equal(currentStatus, fakeUow.ExistingFlight.Status);
        Assert.Equal(currentStatus, result.Data!.Status);
    }

    [Theory]
    [InlineData(FlightStatus.Boarding)]
    [InlineData(FlightStatus.Departed)]
    [InlineData(FlightStatus.Landed)]
    [InlineData(FlightStatus.Cancelled)]
    public async Task Handle_WhenFlightNotScheduledOrDelayed_Throws409_AndChangesNothing(FlightStatus status)
    {
        // Arrange
        var flight = CreateFlight(status);
        var originalDeparture = flight.DepartureTimeUtc;
        var fakeUow = new FakeUnitOfWork { ExistingFlight = flight };
        var handler = CreateHandler(fakeUow);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(CreateCommand(aircraftId: 2, basePrice: 999m), CancellationToken.None));

        // Assert
        Assert.Contains("yalnız Scheduled və ya Delayed", ex.Message);
        Assert.Equal(originalDeparture, flight.DepartureTimeUtc);
        Assert.Equal(1, flight.AircraftId);
        Assert.Equal(150m, flight.BasePrice);
        Assert.Equal(0, fakeUow.SaveCount);
    }

    [Fact]
    public async Task Handle_AircraftChange_WithActiveTickets_ThrowsConflict_AndKeepsAircraft()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight(), HasActiveTickets = true };
        var handler = CreateHandler(fakeUow);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(CreateCommand(aircraftId: 2), CancellationToken.None));

        // Assert
        Assert.Contains("aktiv biletləri var", ex.Message);
        Assert.Equal(1, fakeUow.ExistingFlight.AircraftId);
        Assert.Equal(150m, fakeUow.ExistingFlight.BasePrice);
        Assert.Equal(0, fakeUow.SaveCount);
    }

    [Fact]
    public async Task Handle_AircraftChange_WithActiveHolds_ThrowsConflict()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight(), ActiveHeldSeatIds = [7] };
        var handler = CreateHandler(fakeUow);

        // Act
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(CreateCommand(aircraftId: 2), CancellationToken.None));

        // Assert: holds are checked against the injected clock
        Assert.Contains("hold", ex.Message);
        Assert.Equal(BaseUtc, fakeUow.HoldCheckUtcNow);
        Assert.Equal(1, fakeUow.ExistingFlight.AircraftId);
        Assert.Equal(0, fakeUow.SaveCount);
    }

    [Fact]
    public async Task Handle_AircraftChange_WithoutTicketsOrHolds_Succeeds()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight() };
        var handler = CreateHandler(fakeUow);

        // Act
        var result = await handler.Handle(CreateCommand(aircraftId: 2), CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, fakeUow.ExistingFlight.AircraftId);
        Assert.Equal(1, fakeUow.SaveCount);
    }

    [Fact]
    public async Task Handle_SameAircraft_WithActiveTickets_AllowsScheduleAndPriceChange()
    {
        // Arrange: tickets only block an aircraft swap, not time or price changes
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight(), HasActiveTickets = true, ActiveHeldSeatIds = [7] };
        var handler = CreateHandler(fakeUow);

        // Act
        var result = await handler.Handle(CreateCommand(aircraftId: 1, basePrice: 210m), CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(210m, fakeUow.ExistingFlight.BasePrice);
    }

    [Fact]
    public void UpdatePayload_HasNoStatusField()
    {
        // The status must only change through /status and /cancel, which apply booking and refund rules
        Assert.Null(typeof(UpdateFlightDto).GetProperty("Status"));
        Assert.Null(typeof(UpdateFlightCommand).GetProperty("Status"));
    }

    private class FakeGenericRepo<T> : IGenericRepository<T> where T : BaseEntity
    {
        public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<T?>(null);
        public virtual Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>([]);
        public virtual Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>([]);
        public virtual Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<T?>(null);
        public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public virtual Task<T> AddAsync(T entity, CancellationToken cancellationToken = default) => Task.FromResult(entity);
        public virtual Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public virtual void Update(T entity) { }
        public virtual void Delete(T entity) { }
        public virtual void DeleteRange(IEnumerable<T> entities) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Flight ExistingFlight { get; set; } = null!;
        public Flight? ConflictingFlightToReturn { get; set; }
        public bool HasActiveTickets { get; set; }
        public HashSet<int> ActiveHeldSeatIds { get; set; } = [];
        public DateTime? HoldCheckUtcNow { get; set; }
        public int SaveCount { get; private set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IAircraftRepository Aircrafts => new FakeAircraftRepo();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => new FakeSeatHoldRepo(this);

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepo(FakeUnitOfWork uow) : FakeGenericRepo<Flight>, IFlightRepository
    {
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.ExistingFlight?.Id == flightId ? uow.ExistingFlight : null);
        }

        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.ConflictingFlightToReturn);
        }

        public Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<bool> HasActiveTicketsAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult(uow.HasActiveTickets);
    }

    private sealed class FakeSeatHoldRepo(FakeUnitOfWork uow) : ISeatHoldRepository
    {
        public Task<IReadOnlySet<int>> GetActiveHeldSeatIdsForFlightAsync(int flightId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            uow.HoldCheckUtcNow = utcNow;
            return Task.FromResult<IReadOnlySet<int>>(uow.ActiveHeldSeatIds);
        }

        public Task<IReadOnlyList<SeatHold>> GetActiveHoldsByFlightIdAsync(int flightId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsForFlightAsync(int flightId, Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> ReleaseUserHoldsForFlightAsync(int flightId, Guid userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> ReleaseOtherFlightHoldsForUserAsync(int currentFlightId, Guid userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> DeleteExpiredHoldsForSeatsAsync(int flightId, IReadOnlyCollection<int> seatIds, DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> DeleteAllExpiredHoldsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<SeatHold> holds, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeAircraftRepo : FakeGenericRepo<Aircraft>, IAircraftRepository
    {
        public override Task<Aircraft?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(new Aircraft { Id = id, Model = "Boeing 737", TotalSeats = 189 });
        public Task<Aircraft?> GetAircraftWithSeatsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
        public Task<bool> HasFlightsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Aircraft>>([]);
        public Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
    }
}
