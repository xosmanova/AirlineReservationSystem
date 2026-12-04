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

    private UpdateFlightStatusCommandHandler CreateHandler() => new(_uow, _mapper, _cancellation);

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

    [Fact]
    public async Task Handle_NonCancelStatus_UpdatesStatusAndSaves_WithoutCancellation()
    {
        var flight = SeedFlight(FlightStatus.Scheduled);

        var result = await CreateHandler().Handle(new UpdateFlightStatusCommand(7, FlightStatus.Delayed), CancellationToken.None);

        Assert.Equal(FlightStatus.Delayed, flight.Status);
        Assert.Equal(FlightStatus.Delayed, result.Data!.Status);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Empty(_cancellation.CancelledFlights);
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

        public Task<IReadOnlyList<Application.DTOs.Flight.FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
