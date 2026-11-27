using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Commands.BulkCreateFlights;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class BulkCreateFlightsCommandHandlerTests
{
    private readonly AirlineMappingProfile _mapper = new();

    [Fact]
    public async Task Handle_WhenValidAndNoConflicts_CreatesFlightsForSelectedDays()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new BulkCreateFlightsCommandHandler(fakeUow, _mapper);

        // Date range covering 1 week: Monday to Sunday
        var startDate = new DateOnly(2026, 12, 1); // Tuesday
        var endDate = new DateOnly(2026, 12, 7);   // Monday (7 days total)

        var command = new BulkCreateFlightsCommand(
            FlightNumber: "J2-200",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeOfDay: new TimeSpan(10, 0, 0),
            DurationMinutes: 120,
            StartDate: startDate,
            EndDate: endDate,
            DaysOfWeek: [DayOfWeek.Tuesday, DayOfWeek.Thursday], // 2 matching days
            BasePrice: 160m,
            Stops: 0
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.CreatedFlightsCount);
        Assert.Equal(0, result.Data.SkippedConflictsCount);
        Assert.Equal(2, fakeUow.AddedFlights.Count);
        Assert.All(fakeUow.AddedFlights, f =>
        {
            Assert.Equal("J2-200", f.FlightNumber);
            Assert.Equal(FlightStatus.Scheduled, f.Status);
            Assert.True(f.DepartureTimeUtc.DayOfWeek is DayOfWeek.Tuesday or DayOfWeek.Thursday);
        });
    }

    [Fact]
    public async Task Handle_WhenConflictOccursOnSomeDate_SkipsConflictingDateAndCreatesOthers()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new BulkCreateFlightsCommandHandler(fakeUow, _mapper);

        var startDate = new DateOnly(2026, 12, 1); // Tuesday
        var endDate = new DateOnly(2026, 12, 3);   // Thursday (3 days: Tue, Wed, Thu)

        // Set conflict only on Wednesday
        fakeUow.ConflictingDateUtc = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
        fakeUow.ConflictToReturn = new Flight
        {
            Id = 99,
            FlightNumber = "TK-111",
            DepartureTimeUtc = new DateTime(2026, 12, 2, 9, 30, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2026, 12, 2, 12, 30, 0, DateTimeKind.Utc)
        };

        var command = new BulkCreateFlightsCommand(
            FlightNumber: "J2-200",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeOfDay: new TimeSpan(10, 0, 0),
            DurationMinutes: 120,
            StartDate: startDate,
            EndDate: endDate,
            DaysOfWeek: [], // All days
            BasePrice: 160m,
            Stops: 0
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.CreatedFlightsCount); // Tuesday and Thursday created
        Assert.Equal(1, result.Data.SkippedConflictsCount); // Wednesday skipped
        Assert.Single(result.Data.SkippedReasons);
        Assert.Contains("TK-111", result.Data.SkippedReasons[0]);
    }

    [Fact]
    public async Task Handle_WhenSameAirport_ThrowsBadRequestException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new BulkCreateFlightsCommandHandler(fakeUow, _mapper);

        var command = new BulkCreateFlightsCommand(
            FlightNumber: "J2-200",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 1,
            DepartureTimeOfDay: new TimeSpan(10, 0, 0),
            DurationMinutes: 120,
            StartDate: new DateOnly(2026, 12, 1),
            EndDate: new DateOnly(2026, 12, 5),
            DaysOfWeek: [],
            BasePrice: 160m
        );

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenStartDateAfterEndDate_ThrowsBadRequestException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new BulkCreateFlightsCommandHandler(fakeUow, _mapper);

        var command = new BulkCreateFlightsCommand(
            FlightNumber: "J2-200",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeOfDay: new TimeSpan(10, 0, 0),
            DurationMinutes: 120,
            StartDate: new DateOnly(2026, 12, 10),
            EndDate: new DateOnly(2026, 12, 5),
            DaysOfWeek: [],
            BasePrice: 160m
        );

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(command, CancellationToken.None));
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
        public List<Flight> AddedFlights { get; } = [];
        public DateTime? ConflictingDateUtc { get; set; }
        public Flight? ConflictToReturn { get; set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IAircraftRepository Aircrafts => new FakeAircraftRepo();
        public IAirlineRepository Airlines => new FakeAirlineRepo();
        public IAirportRepository Airports => new FakeAirportRepo();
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
        public override Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken cancellationToken = default)
        {
            uow.AddedFlights.AddRange(entities);
            return Task.CompletedTask;
        }

        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default)
        {
            if (uow.ConflictingDateUtc.HasValue && departureTimeUtc.Date == uow.ConflictingDateUtc.Value.Date)
            {
                return Task.FromResult(uow.ConflictToReturn);
            }
            return Task.FromResult<Flight?>(null);
        }

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
    }

    private sealed class FakeAircraftRepo : FakeGenericRepo<Aircraft>, IAircraftRepository
    {
        public override Task<Aircraft?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Aircraft?>(new Aircraft { Id = id, Model = "Airbus A320", TotalSeats = 180 });
        public Task<Aircraft?> GetAircraftWithSeatsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
        public Task<bool> HasFlightsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Aircraft>>([]);
        public Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
    }

    private sealed class FakeAirlineRepo : FakeGenericRepo<Airline>, IAirlineRepository
    {
        public override Task<Airline?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Airline?>(new Airline { Id = id, Name = "AZAL", Code = "J2" });
        public Task<bool> CodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> HasFlightsOrAircraftAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Airline>> GetAllOrderedAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Airline>>([]);
    }

    private sealed class FakeAirportRepo : FakeGenericRepo<Airport>, IAirportRepository
    {
        public override Task<Airport?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Airport?>(new Airport { Id = id, Name = "Heydar Aliyev", IataCode = "GYD", City = "Baku" });
        public Task<IReadOnlyList<Airport>> SearchAsync(string? searchTerm, int limit = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Airport>>([]);
        public Task<Airport?> GetByIataCodeAsync(string iataCode, CancellationToken cancellationToken = default) => Task.FromResult<Airport?>(null);
        public Task<bool> IataCodeExistsAsync(string iataCode, int? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> HasFlightsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
