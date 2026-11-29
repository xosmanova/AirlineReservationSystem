using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Tracking.Queries.GetFlightTracking;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Tracking;

public class GetFlightTrackingQueryHandlerTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 12, 1, 11, 30, 0, DateTimeKind.Utc);
    private readonly TimeProvider _timeProvider = new FakeClock(FixedUtcNow);
    private readonly ITrackingService _trackingService = new TrackingService();

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public async Task Handle_FlightExists_ReturnsSuccessWithTelemetry()
    {
        // Arrange
        var depTime = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var arrTime = depTime.AddHours(3);

        var flight = new Flight
        {
            Id = 42,
            FlightNumber = "J2-101",
            DepartureAirport = new Airport { Id = 1, IataCode = "GYD", Name = "Baku", Latitude = 40.4675, Longitude = 50.0467 },
            ArrivalAirport = new Airport { Id = 2, IataCode = "IST", Name = "Istanbul", Latitude = 41.2753, Longitude = 28.7519 },
            DepartureTimeUtc = depTime,
            ArrivalTimeUtc = arrTime,
            Status = FlightStatus.Scheduled,
            Airline = new Airline { Name = "AZAL" },
            Aircraft = new Aircraft { Model = "A320" }
        };

        var fakeUow = new FakeUnitOfWork { FlightToReturn = flight };
        var handler = new GetFlightTrackingQueryHandler(fakeUow, _trackingService, _timeProvider);

        // Act
        var result = await handler.Handle(new GetFlightTrackingQuery(42), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(42, result.Data.FlightId);
        Assert.Equal("J2-101", result.Data.FlightNumber);
        Assert.Equal("EnRoute", result.Data.Status);
        Assert.Equal(50.0, result.Data.ProgressPercentage);
        Assert.Equal(90, result.Data.RemainingMinutes);
        Assert.NotEmpty(result.Data.RouteCoordinates);
    }

    [Fact]
    public async Task Handle_FlightNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { FlightToReturn = null };
        var handler = new GetFlightTrackingQueryHandler(fakeUow, _trackingService, _timeProvider);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetFlightTrackingQuery(999), CancellationToken.None));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Flight? FlightToReturn { get; set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepo(FakeUnitOfWork uow) : IFlightRepository
    {
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) =>
            Task.FromResult(uow.FlightToReturn?.Id == flightId ? uow.FlightToReturn : null);

        public Task<Flight?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight> AddAsync(Flight entity, CancellationToken cancellationToken = default) => Task.FromResult(entity);
        public Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Update(Flight entity) { }
        public void Delete(Flight entity) { }
        public void DeleteRange(IEnumerable<Flight> entities) { }

        public Task<IReadOnlyList<Flight>> FindAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> FirstOrDefaultAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Flight, bool>>? predicate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
