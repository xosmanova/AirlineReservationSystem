using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Commands.CreateFlight;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class CreateFlightCommandHandlerTests
{
    private readonly AirlineMappingProfile _mapper = new();

    [Fact]
    public async Task Handle_WhenValidAndNoConflict_CreatesFlightSuccessfully()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new CreateFlightCommandHandler(fakeUow, _mapper);

        var command = new CreateFlightCommand(
            FlightNumber: "J2-101",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeUtc: DateTime.UtcNow.AddDays(1),
            ArrivalTimeUtc: DateTime.UtcNow.AddDays(1).AddHours(3),
            BasePrice: 150m,
            Stops: 0
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("J2-101", result.Data!.FlightNumber);
        Assert.Single(fakeUow.FlightsList);
    }

    [Fact]
    public async Task Handle_WhenScheduleConflictOccurs_ThrowsConflictException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var existingFlight = new Flight
        {
            Id = 1,
            FlightNumber = "J2-050",
            AircraftId = 1,
            DepartureTimeUtc = DateTime.UtcNow.AddDays(1).AddHours(2),
            ArrivalTimeUtc = DateTime.UtcNow.AddDays(1).AddHours(5),
            Status = FlightStatus.Scheduled
        };
        fakeUow.ConflictingFlightToReturn = existingFlight;

        var handler = new CreateFlightCommandHandler(fakeUow, _mapper);

        var command = new CreateFlightCommand(
            FlightNumber: "J2-101",
            AirlineId: 1,
            AircraftId: 1,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeUtc: DateTime.UtcNow.AddDays(1).AddHours(3),
            ArrivalTimeUtc: DateTime.UtcNow.AddDays(1).AddHours(6),
            BasePrice: 150m,
            Stops: 0
        );

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(command, CancellationToken.None));

        Assert.Contains("Təyyarə cədvəl toqquşması", ex.Message);
        Assert.Contains("J2-050", ex.Message);
    }

    [Fact]
    public async Task Handle_WhenAircraftNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { AircraftExists = false };
        var handler = new CreateFlightCommandHandler(fakeUow, _mapper);

        var command = new CreateFlightCommand(
            FlightNumber: "J2-101",
            AirlineId: 1,
            AircraftId: 999,
            DepartureAirportId: 1,
            ArrivalAirportId: 2,
            DepartureTimeUtc: DateTime.UtcNow.AddDays(1),
            ArrivalTimeUtc: DateTime.UtcNow.AddDays(1).AddHours(3),
            BasePrice: 150m,
            Stops: 0
        );

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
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
        public List<Flight> FlightsList { get; } = [];
        public Flight? ConflictingFlightToReturn { get; set; }
        public bool AircraftExists { get; set; } = true;

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IAircraftRepository Aircrafts => new FakeAircraftRepo(this);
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
        public override Task<Flight> AddAsync(Flight entity, CancellationToken cancellationToken = default)
        {
            uow.FlightsList.Add(entity);
            return Task.FromResult(entity);
        }

        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.ConflictingFlightToReturn);
        }

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>(uow.FlightsList);
    }

    private sealed class FakeAircraftRepo(FakeUnitOfWork uow) : FakeGenericRepo<Aircraft>, IAircraftRepository
    {
        public override Task<Aircraft?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            if (!uow.AircraftExists) return Task.FromResult<Aircraft?>(null);
            return Task.FromResult<Aircraft?>(new Aircraft { Id = id, Model = "Airbus A320", TotalSeats = 180 });
        }
        public Task<Aircraft?> GetAircraftWithSeatsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
        public Task<bool> HasFlightsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Aircraft>>([]);
        public Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Aircraft?>(null);
    }

    private sealed class FakeAirlineRepo : FakeGenericRepo<Airline>, IAirlineRepository
    {
        public override Task<Airline?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Airline?>(new Airline { Id = id, Name = "AZAL", Code = "J2" });
        public Task<bool> CodeExistsAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> HasFlightsOrAircraftAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<Airline>> GetAllOrderedAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Airline>>([]);
    }

    private sealed class FakeAirportRepo : FakeGenericRepo<Airport>, IAirportRepository
    {
        public override Task<Airport?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Airport?>(new Airport { Id = id, Name = "Heydar Aliyev", IataCode = "GYD", City = "Baku" });
        public Task<IReadOnlyList<Airport>> SearchAsync(string? searchTerm, int limit = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Airport>>([]);
        public Task<Airport?> GetByIataCodeAsync(string iataCode, CancellationToken cancellationToken = default) => Task.FromResult<Airport?>(null);
        public Task<bool> IataCodeExistsAsync(string iataCode, int? excludeId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> HasFlightsAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
