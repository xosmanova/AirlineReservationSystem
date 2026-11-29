using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatInventory;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Seats;

public class GetFlightSeatInventoryQueryTests
{
    private static Flight CreateFlightWithInventory()
    {
        var aircraft = new Aircraft
        {
            Id = 1,
            Model = "Boeing 737-800",
            TailNumber = "4K-AZ05",
            TotalSeats = 4,
            Seats = new List<Seat>
            {
                new() { Id = 101, AircraftId = 1, RowNumber = 1, ColumnLetter = "A", SeatNumber = "1A", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
                new() { Id = 102, AircraftId = 1, RowNumber = 1, ColumnLetter = "B", SeatNumber = "1B", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m },
                new() { Id = 103, AircraftId = 1, RowNumber = 2, ColumnLetter = "A", SeatNumber = "2A", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m },
                new() { Id = 104, AircraftId = 1, RowNumber = 2, ColumnLetter = "B", SeatNumber = "2B", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m }
            }
        };

        var passenger = new Passenger
        {
            Id = 1,
            FirstName = "Nigar",
            LastName = "Hüseynova"
        };

        var booking = new Booking
        {
            Id = 1,
            PnrCode = "AZ9988",
            Status = BookingStatus.Confirmed
        };

        var ticket = new Ticket
        {
            Id = 1,
            FlightId = 10,
            SeatId = 101, // 1A occupied
            Passenger = passenger,
            Booking = booking,
            IsCancelled = false,
            IsDeleted = false
        };

        var block = new FlightSeatBlock
        {
            Id = 1,
            FlightId = 10,
            SeatId = 102, // 1B blocked
            Reason = "Pilot Rest",
            BlockedBy = "Chief Dispatcher",
            IsDeleted = false
        };

        return new Flight
        {
            Id = 10,
            FlightNumber = "J2-555",
            BasePrice = 100m,
            DepartureTimeUtc = DateTime.UtcNow.AddDays(1),
            ArrivalTimeUtc = DateTime.UtcNow.AddDays(1).AddHours(2),
            Status = FlightStatus.Scheduled,
            Aircraft = aircraft,
            AircraftId = 1,
            DepartureAirport = new Airport { Name = "Heydar Aliyev", IataCode = "GYD", City = "Baku" },
            ArrivalAirport = new Airport { Name = "Tbilisi Airport", IataCode = "TBS", City = "Tbilisi" },
            Tickets = new List<Ticket> { ticket },
            SeatBlocks = new List<FlightSeatBlock> { block }
        };
    }

    [Fact]
    public async Task Handle_WhenFlightExists_ReturnsInventoryWithPassengerAndBlockDetails()
    {
        // Arrange
        var flight = CreateFlightWithInventory();
        var fakeUow = new FakeUnitOfWork { FlightToReturn = flight };
        var handler = new GetFlightSeatInventoryQueryHandler(fakeUow);

        // Act
        var result = await handler.Handle(new GetFlightSeatInventoryQuery(10), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(10, result.Data!.FlightId);
        Assert.Equal("J2-555", result.Data.FlightNumber);
        Assert.Equal(4, result.Data.TotalSeats);
        Assert.Equal(1, result.Data.OccupiedSeatsCount); // 1A
        Assert.Equal(1, result.Data.BlockedSeatsCount);  // 1B
        Assert.Equal(2, result.Data.AvailableSeatsCount); // 2A, 2B

        // Verify occupied seat passenger name and PNR
        var seat1A = result.Data.Rows.SelectMany(r => r.Seats).First(s => s.SeatNumber == "1A");
        Assert.Equal(SeatStatus.Occupied, seat1A.Status);
        Assert.Equal("Nigar Hüseynova", seat1A.PassengerName);
        Assert.Equal("AZ9988", seat1A.PnrCode);

        // Verify blocked seat details
        var seat1B = result.Data.Rows.SelectMany(r => r.Seats).First(s => s.SeatNumber == "1B");
        Assert.Equal(SeatStatus.Blocked, seat1B.Status);
        Assert.Equal("Pilot Rest", seat1B.BlockReason);
        Assert.Equal("Chief Dispatcher", seat1B.BlockedBy);

        // Verify available seat details
        var seat2A = result.Data.Rows.SelectMany(r => r.Seats).First(s => s.SeatNumber == "2A");
        Assert.Equal(SeatStatus.Available, seat2A.Status);
        Assert.Null(seat2A.PassengerName);
    }

    [Fact]
    public async Task Handle_WhenFlightNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { FlightToReturn = null };
        var handler = new GetFlightSeatInventoryQueryHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetFlightSeatInventoryQuery(999), CancellationToken.None));
    }

    #region Fakes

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
        public Flight? FlightToReturn { get; set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public ISeatHoldRepository SeatHolds => new FakeSeatHoldRepo();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => new FakeGenericRepo<T>();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepo(FakeUnitOfWork uow) : FakeGenericRepo<Flight>, IFlightRepository
    {
        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) =>
            Task.FromResult(uow.FlightToReturn?.Id == flightId ? uow.FlightToReturn : null);

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeSeatHoldRepo : ISeatHoldRepository
    {
        public Task<IReadOnlyList<SeatHold>> GetActiveHoldsByFlightIdAsync(int flightId, DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SeatHold>>([]);
        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsForFlightAsync(int flightId, Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SeatHold>>([]);
        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SeatHold>>([]);
        public Task<IReadOnlySet<int>> GetActiveHeldSeatIdsForFlightAsync(int flightId, DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlySet<int>>(new HashSet<int>());
        public Task<int> ReleaseUserHoldsForFlightAsync(int flightId, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> ReleaseOtherFlightHoldsForUserAsync(int currentFlightId, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> DeleteExpiredHoldsForSeatsAsync(int flightId, IReadOnlyCollection<int> seatIds, DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> DeleteAllExpiredHoldsAsync(DateTime utcNow, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task AddRangeAsync(IEnumerable<SeatHold> holds, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    #endregion
}
