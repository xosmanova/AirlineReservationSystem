using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.DTOs.Seat;
using AirlineReservation.Application.Features.Seats.Commands.BlockFlightSeat;
using AirlineReservation.Application.Features.Seats.Commands.UnblockFlightSeat;
using AirlineReservation.Application.Features.Seats.Queries.GetFlightSeatBlocks;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Seats;

public class FlightSeatBlockCommandTests
{
    private static (Flight Flight, Seat Seat) CreateFlightAndSeat(int flightId = 1, int seatId = 10, int aircraftId = 5)
    {
        var flight = new Flight
        {
            Id = flightId,
            FlightNumber = "J2-101",
            AircraftId = aircraftId,
            DepartureTimeUtc = DateTime.UtcNow.AddDays(2),
            ArrivalTimeUtc = DateTime.UtcNow.AddDays(2).AddHours(3),
            Status = FlightStatus.Scheduled
        };

        var seat = new Seat
        {
            Id = seatId,
            AircraftId = aircraftId,
            SeatNumber = "12A",
            SeatClass = SeatClass.Economy,
            RowNumber = 12,
            ColumnLetter = "A"
        };

        return (flight, seat);
    }

    [Fact]
    public async Task BlockSeat_WhenSeatIsBookedWithActiveTicket_ThrowsConflictException()
    {
        // Arrange
        var (flight, seat) = CreateFlightAndSeat();
        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = flight,
            SeatToReturn = seat,
            HasActiveTicket = true
        };

        var handler = new BlockFlightSeatCommandHandler(fakeUow);
        var command = new BlockFlightSeatCommand(1, 10, "Maintenance");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(command, CancellationToken.None));
        Assert.Contains("Rezerv edilmiş (dolu) oturacağı bloklamaq olmaz", ex.Message);
    }

    [Fact]
    public async Task BlockSeat_WhenValidAndUnbooked_CreatesBlockSuccessfully()
    {
        // Arrange
        var (flight, seat) = CreateFlightAndSeat();
        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = flight,
            SeatToReturn = seat,
            HasActiveTicket = false
        };

        var handler = new BlockFlightSeatCommandHandler(fakeUow);
        var command = new BlockFlightSeatCommand(1, 10, "VIP Reservation", "AdminUser");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Single(fakeUow.BlocksList);
        Assert.Equal(1, fakeUow.BlocksList[0].FlightId);
        Assert.Equal(10, fakeUow.BlocksList[0].SeatId);
        Assert.Equal("VIP Reservation", fakeUow.BlocksList[0].Reason);
        Assert.Equal("AdminUser", fakeUow.BlocksList[0].BlockedBy);
        Assert.Equal(1, fakeUow.SaveChangesCallCount);
    }

    [Fact]
    public async Task BlockSeat_WhenFlightNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { FlightToReturn = null };
        var handler = new BlockFlightSeatCommandHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new BlockFlightSeatCommand(999, 10), CancellationToken.None));
    }

    [Fact]
    public async Task BlockSeat_WhenSeatNotOnFlightAircraft_ThrowsBadRequestException()
    {
        // Arrange
        var (flight, seat) = CreateFlightAndSeat(aircraftId: 5);
        seat.AircraftId = 99; // Different aircraft

        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = flight,
            SeatToReturn = seat
        };

        var handler = new BlockFlightSeatCommandHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(new BlockFlightSeatCommand(1, 10), CancellationToken.None));
    }

    [Fact]
    public async Task BlockSeat_WhenAlreadyBlocked_ThrowsConflictException()
    {
        // Arrange
        var (flight, seat) = CreateFlightAndSeat();
        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = flight,
            SeatToReturn = seat,
            BlocksList = [new FlightSeatBlock { Id = 1, FlightId = 1, SeatId = 10, IsDeleted = false }]
        };

        var handler = new BlockFlightSeatCommandHandler(fakeUow);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new BlockFlightSeatCommand(1, 10), CancellationToken.None));
        Assert.Contains("artıq bloklanıb", ex.Message);
    }

    [Fact]
    public async Task UnblockSeat_WhenActiveBlockExists_SoftDeletesBlock()
    {
        // Arrange
        var block = new FlightSeatBlock { Id = 5, FlightId = 1, SeatId = 10, IsDeleted = false };
        var fakeUow = new FakeUnitOfWork { BlocksList = [block] };
        var handler = new UnblockFlightSeatCommandHandler(fakeUow);

        // Act
        var result = await handler.Handle(new UnblockFlightSeatCommand(1, 10), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.True(block.IsDeleted);
        Assert.Equal(1, fakeUow.SaveChangesCallCount);
    }

    [Fact]
    public async Task UnblockSeat_WhenNoActiveBlock_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { BlocksList = [] };
        var handler = new UnblockFlightSeatCommandHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new UnblockFlightSeatCommand(1, 10), CancellationToken.None));
    }

    [Fact]
    public async Task GetFlightSeatBlocks_ReturnsActiveBlocks()
    {
        // Arrange
        var (flight, seat) = CreateFlightAndSeat();
        var block = new FlightSeatBlock
        {
            Id = 1,
            FlightId = 1,
            SeatId = 10,
            Reason = "Crew Rest",
            BlockedBy = "Dispatcher",
            IsDeleted = false
        };

        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = flight,
            SeatToReturn = seat,
            BlocksList = [block]
        };

        var handler = new GetFlightSeatBlocksQueryHandler(fakeUow);

        // Act
        var result = await handler.Handle(new GetFlightSeatBlocksQuery(1), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Single(result.Data!);
        Assert.Equal("12A", result.Data![0].SeatNumber);
        Assert.Equal("Crew Rest", result.Data[0].Reason);
    }

    #region Fakes

    private class FakeGenericRepo<T> : IGenericRepository<T> where T : BaseEntity
    {
        protected readonly List<T> Items;
        public FakeGenericRepo(List<T>? items = null) => Items = items ?? [];

        public virtual Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(i => i.Id == id && !i.IsDeleted));

        public virtual Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<T>>(Items.Where(i => !i.IsDeleted).ToList());

        public virtual Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            var func = predicate.Compile();
            return Task.FromResult<IReadOnlyList<T>>(Items.Where(func).ToList());
        }

        public virtual Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            var func = predicate.Compile();
            return Task.FromResult(Items.FirstOrDefault(func));
        }

        public virtual Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            var func = predicate.Compile();
            return Task.FromResult(Items.Any(func));
        }

        public virtual Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
        {
            if (predicate == null) return Task.FromResult(Items.Count(i => !i.IsDeleted));
            var func = predicate.Compile();
            return Task.FromResult(Items.Count(func));
        }

        public virtual Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            if (entity.Id == 0) entity.Id = Items.Count + 1;
            Items.Add(entity);
            return Task.FromResult(entity);
        }

        public virtual Task AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            foreach (var e in entities)
            {
                if (e.Id == 0) e.Id = Items.Count + 1;
                Items.Add(e);
            }
            return Task.CompletedTask;
        }

        public virtual void Update(T entity) { }
        public virtual void Delete(T entity) { entity.IsDeleted = true; }
        public virtual void DeleteRange(IEnumerable<T> entities)
        {
            foreach (var e in entities) e.IsDeleted = true;
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Flight? FlightToReturn { get; set; }
        public Seat? SeatToReturn { get; set; }
        public bool HasActiveTicket { get; set; }
        public List<FlightSeatBlock> BlocksList { get; set; } = [];
        public int SaveChangesCallCount { get; private set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public ISeatRepository Seats => new FakeSeatRepo(this);
        public ISeatHoldRepository SeatHolds => new FakeSeatHoldRepo();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity
        {
            if (typeof(T) == typeof(Ticket))
            {
                var tickets = new List<Ticket>();
                if (HasActiveTicket && FlightToReturn != null && SeatToReturn != null)
                {
                    tickets.Add(new Ticket
                    {
                        Id = 1,
                        FlightId = FlightToReturn.Id,
                        SeatId = SeatToReturn.Id,
                        IsDeleted = false,
                        IsCancelled = false
                    });
                }
                return (IGenericRepository<T>)(object)new FakeGenericRepo<Ticket>(tickets);
            }

            if (typeof(T) == typeof(FlightSeatBlock))
            {
                return (IGenericRepository<T>)(object)new FakeGenericRepo<FlightSeatBlock>(BlocksList);
            }

            return new FakeGenericRepo<T>();
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCallCount++;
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
        public override Task<Flight?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(uow.FlightToReturn?.Id == id ? uow.FlightToReturn : null);

        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) =>
            Task.FromResult(uow.FlightToReturn?.Id == flightId ? uow.FlightToReturn : null);

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null, int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default) => Task.FromResult<(IReadOnlyList<FlightDto>, int)>(([], 0));
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<Flight?> GetConflictingFlightAsync(int aircraftId, DateTime departureTimeUtc, DateTime arrivalTimeUtc, int? excludeFlightId = null, TimeSpan? turnaroundBuffer = null, CancellationToken cancellationToken = default) => Task.FromResult<Flight?>(null);
        public Task<IReadOnlyList<FlightRouteSummaryDto>> GetFlightRoutesSummaryAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<FlightRouteSummaryDto>>([]);
    }

    private sealed class FakeSeatRepo(FakeUnitOfWork uow) : FakeGenericRepo<Seat>, ISeatRepository
    {
        public override Task<Seat?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(uow.SeatToReturn?.Id == id ? uow.SeatToReturn : null);

        public override Task<IReadOnlyList<Seat>> FindAsync(Expression<Func<Seat, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Seat>>(uow.SeatToReturn != null ? [uow.SeatToReturn] : []);

        public Task<IReadOnlyList<Seat>> GetSeatsByAircraftIdAsync(int aircraftId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Seat>>(uow.SeatToReturn != null ? [uow.SeatToReturn] : []);

        public Task<IReadOnlyList<int>> GetOccupiedSeatIdsForFlightAsync(int flightId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<int>>([]);

        public Task<IReadOnlyList<Seat>> GetSeatsWithStatusForFlightAsync(int flightId, int aircraftId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Seat>>(uow.SeatToReturn != null ? [uow.SeatToReturn] : []);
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
