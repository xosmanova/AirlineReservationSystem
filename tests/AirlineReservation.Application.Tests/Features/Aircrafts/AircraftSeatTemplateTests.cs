using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Aircraft;
using AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftRowSeats;
using AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraftSeatTemplate;
using AirlineReservation.Application.Features.Aircrafts.Queries.GetAircraftSeatTemplate;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Aircrafts;

public class AircraftSeatTemplateTests
{
    private static Aircraft CreateTestAircraft(int aircraftId = 1)
    {
        var airline = new Airline { Id = 1, Name = "Azerbaijan Airlines", Code = "J2" };
        var aircraft = new Aircraft
        {
            Id = aircraftId,
            Model = "Airbus A320",
            TailNumber = "4K-AZ01",
            TotalSeats = 6,
            AirlineId = 1,
            Airline = airline,
            Seats = new List<Seat>
            {
                new() { Id = 1, AircraftId = aircraftId, RowNumber = 1, ColumnLetter = "A", SeatNumber = "1A", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m, IsWindow = true, IsAisle = false, IsExitRow = false },
                new() { Id = 2, AircraftId = aircraftId, RowNumber = 1, ColumnLetter = "B", SeatNumber = "1B", SeatClass = SeatClass.Business, BasePriceMultiplier = 2.0m, IsWindow = false, IsAisle = true, IsExitRow = false },
                new() { Id = 3, AircraftId = aircraftId, RowNumber = 2, ColumnLetter = "A", SeatNumber = "2A", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m, IsWindow = true, IsAisle = false, IsExitRow = false },
                new() { Id = 4, AircraftId = aircraftId, RowNumber = 2, ColumnLetter = "B", SeatNumber = "2B", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m, IsWindow = false, IsAisle = true, IsExitRow = false },
                new() { Id = 5, AircraftId = aircraftId, RowNumber = 3, ColumnLetter = "A", SeatNumber = "3A", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m, IsWindow = true, IsAisle = false, IsExitRow = true },
                new() { Id = 6, AircraftId = aircraftId, RowNumber = 3, ColumnLetter = "B", SeatNumber = "3B", SeatClass = SeatClass.Economy, BasePriceMultiplier = 1.0m, IsWindow = false, IsAisle = true, IsExitRow = true }
            }
        };

        foreach (var seat in aircraft.Seats)
        {
            seat.Aircraft = aircraft;
        }

        return aircraft;
    }

    [Fact]
    public async Task GetAircraftSeatTemplate_WhenAircraftExists_ReturnsTemplateDto()
    {
        // Arrange
        var aircraft = CreateTestAircraft(1);
        var fakeUow = new FakeUnitOfWork { AircraftToReturn = aircraft };
        var handler = new GetAircraftSeatTemplateQueryHandler(fakeUow);

        // Act
        var result = await handler.Handle(new GetAircraftSeatTemplateQuery(1), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.AircraftId);
        Assert.Equal("Airbus A320", result.Data.Model);
        Assert.Equal("4K-AZ01", result.Data.TailNumber);
        Assert.Equal(6, result.Data.Seats.Count);
        Assert.Equal("1A", result.Data.Seats[0].SeatNumber);
        Assert.Equal(SeatClass.Business, result.Data.Seats[0].SeatClass);
    }

    [Fact]
    public async Task GetAircraftSeatTemplate_WhenAircraftNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { AircraftToReturn = null };
        var handler = new GetAircraftSeatTemplateQueryHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetAircraftSeatTemplateQuery(999), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAircraftSeatTemplate_WhenValid_UpdatesSpecificSeats()
    {
        // Arrange
        var aircraft = CreateTestAircraft(1);
        var fakeUow = new FakeUnitOfWork { AircraftToReturn = aircraft };
        var handler = new UpdateAircraftSeatTemplateCommandHandler(fakeUow);

        var updateItems = new List<UpdateSeatTemplateDto>
        {
            new() { SeatId = 3, SeatClass = SeatClass.PremiumEconomy, BasePriceMultiplier = 1.5m, IsExitRow = true }
        };

        // Act
        var result = await handler.Handle(new UpdateAircraftSeatTemplateCommand(1, updateItems), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        var updatedSeat = aircraft.Seats.First(s => s.Id == 3);
        Assert.Equal(SeatClass.PremiumEconomy, updatedSeat.SeatClass);
        Assert.Equal(1.5m, updatedSeat.BasePriceMultiplier);
        Assert.True(updatedSeat.IsExitRow);
        Assert.Equal(1, fakeUow.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateAircraftRowSeats_WhenValidRange_BulkUpdatesRowClassAndMultiplier()
    {
        // Arrange
        var aircraft = CreateTestAircraft(1);
        var fakeUow = new FakeUnitOfWork { AircraftToReturn = aircraft };
        var handler = new UpdateAircraftRowSeatsCommandHandler(fakeUow);

        var command = new UpdateAircraftRowSeatsCommand(
            AircraftId: 1,
            FromRow: 2,
            ToRow: 3,
            SeatClass: SeatClass.First,
            BasePriceMultiplier: 3.5m,
            IsExitRow: true
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        var row2And3Seats = aircraft.Seats.Where(s => s.RowNumber is 2 or 3).ToList();
        Assert.Equal(4, row2And3Seats.Count);
        Assert.All(row2And3Seats, s =>
        {
            Assert.Equal(SeatClass.First, s.SeatClass);
            Assert.Equal(3.5m, s.BasePriceMultiplier);
            Assert.True(s.IsExitRow);
        });
        Assert.Equal(1, fakeUow.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateAircraftRowSeats_WhenFromRowGreaterThanToRow_ThrowsBadRequestException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var handler = new UpdateAircraftRowSeatsCommandHandler(fakeUow);

        var command = new UpdateAircraftRowSeatsCommand(
            AircraftId: 1,
            FromRow: 5,
            ToRow: 2,
            SeatClass: SeatClass.Business,
            BasePriceMultiplier: 2.0m
        );

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() =>
            handler.Handle(command, CancellationToken.None));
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
        public Aircraft? AircraftToReturn { get; set; }
        public int SaveChangesCallCount { get; private set; }

        public IAircraftRepository Aircrafts => new FakeAircraftRepo(this);
        public IFlightRepository Flights => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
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

    private sealed class FakeAircraftRepo(FakeUnitOfWork uow) : FakeGenericRepo<Aircraft>, IAircraftRepository
    {
        public Task<IReadOnlyList<Aircraft>> GetAllWithAirlineAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Aircraft>>(uow.AircraftToReturn != null ? new[] { uow.AircraftToReturn } : []);
        }

        public Task<Aircraft?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.AircraftToReturn);
        }
    }

    #endregion
}
