using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Mappings;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class UpdateFlightStatusCommandHandlerTests
{
    private readonly AirlineMappingProfile _mapper = new();
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeCancellationService _cancellation = new();

    private static readonly DateTime NowUtc = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private UpdateFlightStatusCommandHandler CreateHandler() =>
        new(_uow, _mapper, _cancellation, new FakeClock(new DateTimeOffset(NowUtc)));

    private Flight SeedFlight(FlightStatus status)
    {
        // Fully loaded like GetFlightWithDetailsAsync returns it (the mapper reads the navigations)
        var flight = new Flight
        {
            Id = 7,
            FlightNumber = "J2-700",
            Status = status,
            Airline = new Airline { Id = 1, Name = "AZAL", Code = "J2" },
            Aircraft = new Aircraft { Id = 1, Model = "Airbus A320", TotalSeats = 180 },
            DepartureAirport = new Airport { Id = 1, City = "Baku", IataCode = "GYD" },
            ArrivalAirport = new Airport { Id = 2, City = "Istanbul", IataCode = "IST" }
        };
        _uow.Flight = flight;
        return flight;
    }

    [Fact]
    public async Task Handle_Cancelled_DelegatesToSharedCancellationService_WithoutOwnSave()
    {
        var flight = SeedFlight(FlightStatus.Scheduled);
        _cancellation.Outcome = new FlightCancellationOutcome(2, 1, 150m, DateTime.UtcNow);

        var result = await CreateHandler().Handle(new UpdateFlightStatusCommand(7, FlightStatus.Cancelled), CancellationToken.None);

        Assert.Same(flight, Assert.Single(_cancellation.CancelledFlights));
        Assert.Equal(0, _uow.SaveCount); // the service owns the transaction
        Assert.True(result.Success);
        Assert.Contains("geri qaytarıla bilmədi", result.Message); // refund failure is not hidden on this endpoint either
    }

    [Fact]
    public async Task Handle_Cancelled_WhenAlreadyCancelled_PropagatesConflict()
    {
        SeedFlight(FlightStatus.Cancelled);
        _cancellation.ThrowConflict = true;

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(7, FlightStatus.Cancelled), CancellationToken.None));
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled, FlightStatus.Delayed)]
    [InlineData(FlightStatus.Scheduled, FlightStatus.Boarding)]
    [InlineData(FlightStatus.Delayed, FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Delayed, FlightStatus.Boarding)]
    [InlineData(FlightStatus.Boarding, FlightStatus.Delayed)]
    [InlineData(FlightStatus.Boarding, FlightStatus.Departed)]
    [InlineData(FlightStatus.Departed, FlightStatus.Landed)]
    public async Task Handle_AllowedTransition_WritesConditionally_FromCheckedStatus(FlightStatus from, FlightStatus to)
    {
        var flight = SeedFlight(from);

        var result = await CreateHandler().Handle(new UpdateFlightStatusCommand(7, to), CancellationToken.None);

        Assert.Equal((7, from, to, NowUtc), Assert.Single(_uow.AtomicCalls));
        Assert.Equal(to, flight.Status);
        Assert.Equal(to, result.Data!.Status);
        Assert.Equal(0, _uow.SaveCount); // no tracked full-entity save that could overwrite a parallel change
        Assert.Empty(_cancellation.CancelledFlights);
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled, FlightStatus.Departed)]
    [InlineData(FlightStatus.Scheduled, FlightStatus.Landed)]
    [InlineData(FlightStatus.Delayed, FlightStatus.Departed)]
    [InlineData(FlightStatus.Delayed, FlightStatus.Landed)]
    [InlineData(FlightStatus.Boarding, FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Boarding, FlightStatus.Landed)]
    [InlineData(FlightStatus.Departed, FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Departed, FlightStatus.Delayed)]
    [InlineData(FlightStatus.Departed, FlightStatus.Boarding)]
    public async Task Handle_ForbiddenTransition_Throws409_ListingAllowedStatuses(FlightStatus from, FlightStatus to)
    {
        var flight = SeedFlight(from);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(7, to), CancellationToken.None));

        Assert.Contains("İcazə verilən", ex.Message);
        Assert.Equal(from, flight.Status);
        Assert.Empty(_uow.AtomicCalls);
    }

    [Theory]
    [InlineData(FlightStatus.Landed, FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Landed, FlightStatus.Departed)]
    [InlineData(FlightStatus.Cancelled, FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Cancelled, FlightStatus.Delayed)]
    public async Task Handle_FromFinalStatus_Throws409(FlightStatus from, FlightStatus to)
    {
        SeedFlight(from);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(7, to), CancellationToken.None));

        Assert.Contains("son statusdur", ex.Message);
        Assert.Empty(_uow.AtomicCalls);
    }

    [Theory]
    [InlineData(FlightStatus.Scheduled)]
    [InlineData(FlightStatus.Delayed)]
    [InlineData(FlightStatus.Boarding)]
    [InlineData(FlightStatus.Departed)]
    [InlineData(FlightStatus.Landed)]
    public async Task Handle_SameStatus_Throws409(FlightStatus status)
    {
        SeedFlight(status);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(7, status), CancellationToken.None));

        Assert.Contains("artıq", ex.Message);
        Assert.Empty(_uow.AtomicCalls);
    }

    [Fact]
    public async Task Handle_WhenStatusChangedConcurrently_Throws409_AndKeepsLoadedStatus()
    {
        var flight = SeedFlight(FlightStatus.Boarding);
        _uow.AtomicResult = 0; // e.g. another admin cancelled the flight in the meantime

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(7, FlightStatus.Departed), CancellationToken.None));

        Assert.Contains("bu arada", ex.Message);
        Assert.Equal(FlightStatus.Boarding, flight.Status);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public async Task Handle_UnknownFlight_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateHandler().Handle(new UpdateFlightStatusCommand(999, FlightStatus.Delayed), CancellationToken.None));
    }

    private sealed class FakeCancellationService : IFlightCancellationService
    {
        public List<Flight> CancelledFlights { get; } = [];
        public FlightCancellationOutcome Outcome { get; set; } = new(0, 0, 0m, DateTime.UtcNow);
        public bool ThrowConflict { get; set; }

        public Task<FlightCancellationOutcome> CancelAsync(Flight flight, CancellationToken cancellationToken = default)
        {
            if (ThrowConflict)
            {
                throw new ConflictException("artıq ləğv edilib");
            }

            CancelledFlights.Add(flight);
            flight.Status = FlightStatus.Cancelled;
            return Task.FromResult(Outcome);
        }
    }

    private class FakeGenericRepo<T> : IGenericRepository<T> where T : BaseEntity
    {
        public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<T?>(null);
        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>([]);
        public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<T>>([]);
        public Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<T?>(null);
        public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default) => Task.FromResult(entity);
        public Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Update(T entity) { }
        public void Delete(T entity) { }
        public void DeleteRange(IEnumerable<T> entities) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Flight? Flight { get; set; }
        public int SaveCount { get; private set; }
        public List<(int FlightId, FlightStatus Expected, FlightStatus New, DateTime UpdatedAtUtc)> AtomicCalls { get; } = [];
        public int AtomicResult { get; set; } = 1;

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IBookingRepository Bookings => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepo(FakeUnitOfWork uow) : FakeGenericRepo<Flight>, IFlightRepository
    {
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default)
            => Task.FromResult(uow.Flight?.Id == flightId ? uow.Flight : null);

        public Task<int> TryChangeStatusAtomicAsync(int flightId, FlightStatus expectedStatus, FlightStatus newStatus, DateTime updatedAtUtc, CancellationToken cancellationToken = default)
        {
            uow.AtomicCalls.Add((flightId, expectedStatus, newStatus, updatedAtUtc));
            return Task.FromResult(uow.AtomicResult);
        }

        public Task<IReadOnlyList<Application.DTOs.Flight.FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
