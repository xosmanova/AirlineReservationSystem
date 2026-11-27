using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightRoutes;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class GetFlightRoutesQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsGroupedRoutesSummarySuccessfully()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        fakeUow.RoutesToReturn =
        [
            new FlightRouteSummaryDto(1, "GYD", "Baku", "Heydar Aliyev", 2, "IST", "Istanbul", "Istanbul Airport", 5, 220m, 180m, 260m),
            new FlightRouteSummaryDto(1, "GYD", "Baku", "Heydar Aliyev", 3, "DXB", "Dubai", "Dubai Intl", 3, 310m, 290m, 350m)
        ];

        var handler = new GetFlightRoutesQueryHandler(fakeUow);

        // Act
        var result = await handler.Handle(new GetFlightRoutesQuery(), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.Count);
        Assert.Equal("GYD", result.Data[0].DepartureAirportIata);
        Assert.Equal("IST", result.Data[0].ArrivalAirportIata);
        Assert.Equal(5, result.Data[0].FlightCount);
        Assert.Equal(220m, result.Data[0].AveragePrice);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public IReadOnlyList<FlightRouteSummaryDto> RoutesToReturn { get; set; } = [];

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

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
        public Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.RoutesToReturn);
        }

        public Task<Flight?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<IReadOnlyList<Flight>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> FindAsync(System.Linq.Expressions.Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<Flight?> FirstOrDefaultAsync(System.Linq.Expressions.Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<Flight, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<Flight> AddAsync(Flight entity, CancellationToken cancellationToken = default) => Task.FromResult(entity);
        public Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Update(Flight entity) { }
        public void Delete(Flight entity) { }
        public void DeleteRange(IEnumerable<Flight> entities) { }
        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
    }
}
