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
    // Fixed reference date: the handler does not read the clock, so no real "now" is needed
    private static readonly DateTime BaseUtc = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private readonly AirlineMappingProfile _mapper = new();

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
        var handler = new UpdateFlightCommandHandler(fakeUow, _mapper);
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
        var handler = new UpdateFlightCommandHandler(fakeUow, _mapper);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(CreateCommand(), CancellationToken.None));

        Assert.Contains("Təyyarə cədvəl toqquşması", ex.Message);
        Assert.Contains("TK-400", ex.Message);
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Delayed)]
    [InlineData(FlightStatus.Boarding)]
    public async Task Handle_NeverChangesFlightStatus(FlightStatus currentStatus)
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { ExistingFlight = CreateFlight(currentStatus) };
        var handler = new UpdateFlightCommandHandler(fakeUow, _mapper);

        // Act
        var result = await handler.Handle(CreateCommand(), CancellationToken.None);

        // Assert: schedule changed, status untouched (no hidden cancellation without refunds)
        Assert.True(result.Success);
        Assert.Equal(currentStatus, fakeUow.ExistingFlight.Status);
        Assert.Equal(currentStatus, result.Data!.Status);
    }

    [Fact]
    public async Task Handle_WhenFlightAlreadyCancelled_SkipsScheduleConflictCheck()
    {
        // Arrange: a cancelled flight does not occupy its aircraft
        var fakeUow = new FakeUnitOfWork
        {
            ExistingFlight = CreateFlight(FlightStatus.Cancelled),
            ConflictingFlightToReturn = new Flight { Id = 99, FlightNumber = "CONFLICT-99" }
        };
        var handler = new UpdateFlightCommandHandler(fakeUow, _mapper);

        // Act
        var result = await handler.Handle(CreateCommand(), CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(FlightStatus.Cancelled, fakeUow.ExistingFlight.Status);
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

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IAircraftRepository Aircrafts => new FakeAircraftRepo();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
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
