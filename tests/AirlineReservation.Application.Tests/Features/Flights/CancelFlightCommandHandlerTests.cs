using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Flights.Commands.CancelFlight;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class CancelFlightCommandHandlerTests
{
    // The handler runs against the real FlightCancellationService (only persistence and gateway are faked)
    private static CancelFlightCommandHandler CreateHandler(FakeUnitOfWork uow, IPaymentGateway? gateway = null) =>
        new(uow, new FlightCancellationService(
            uow,
            gateway ?? new FakePaymentGateway(),
            TimeProvider.System,
            NullLogger<FlightCancellationService>.Instance));

    [Fact]
    public async Task Handle_WhenRefundFails_ReportsRefundFailedCount_AndWarnsInMessage()
    {
        var fakeUow = new FakeUnitOfWork
        {
            FlightToReturn = new Flight { Id = 42, FlightNumber = "J2-075", Status = FlightStatus.Scheduled }
        };
        var booking = new Booking
        {
            Id = 100,
            Status = BookingStatus.Confirmed,
            TotalAmount = 250m,
            Tickets = [new Ticket { Id = 1, FlightId = 42, Price = 250m }],
            Payment = new Payment { Id = 1, Amount = 250m, Status = PaymentStatus.Success, TransactionReference = "TX-1" }
        };
        fakeUow.ActiveBookingsToReturn.Add(booking);

        var result = await CreateHandler(fakeUow, new FakePaymentGateway { ReversalSucceeds = false })
            .Handle(new CancelFlightCommand(42), CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.RefundFailedCount);
        Assert.Equal(0m, result.Data.TotalRefundedAmount);
        Assert.Equal(PaymentStatus.RefundFailed, booking.Payment.Status);
        Assert.Contains("geri qaytarıla bilmədi", result.Message);
    }

    [Fact]
    public async Task Handle_WhenFlightHasActiveBookings_CancelsFlightAndIssues100PercentRefund()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var fakeGateway = new FakePaymentGateway();
        var handler = CreateHandler(fakeUow, fakeGateway);

        var flight = new Flight
        {
            Id = 42,
            FlightNumber = "J2-075",
            Status = FlightStatus.Scheduled
        };
        fakeUow.FlightToReturn = flight;

        var ticket1 = new Ticket
        {
            Id = 1,
            FlightId = 42,
            Price = 250m,
            IsCancelled = false
        };

        var booking = new Booking
        {
            Id = 100,
            PnrCode = "ABC123",
            Status = BookingStatus.Confirmed,
            TotalAmount = 250m,
            Tickets = [ticket1],
            Payment = new Payment
            {
                Id = 1,
                Amount = 250m,
                Status = PaymentStatus.Success,
                TransactionReference = "TX-998877"
            }
        };

        fakeUow.ActiveBookingsToReturn.Add(booking);

        // Act
        var result = await handler.Handle(new CancelFlightCommand(42), CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(FlightStatus.Cancelled, flight.Status);
        Assert.Equal(1, result.Data!.CancelledBookingsCount);
        Assert.Equal(250m, result.Data.TotalRefundedAmount);

        // Verify booking state
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(250m, booking.RefundAmount);
        Assert.NotNull(booking.CancelledAtUtc);

        // Verify ticket state
        Assert.True(ticket1.IsCancelled);
        Assert.NotNull(ticket1.CancelledAtUtc);

        // Verify payment & reversal
        Assert.Equal(PaymentStatus.Refunded, booking.Payment.Status);
        Assert.True(fakeGateway.ReverseWasCalled);
        Assert.Equal("TX-998877", fakeGateway.LastReversalRequest?.TransactionReference);
        Assert.Equal(250m, fakeGateway.LastReversalRequest?.Amount);
    }

    [Fact]
    public async Task Handle_WhenFlightAlreadyCancelled_ThrowsConflictException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork();
        var flight = new Flight
        {
            Id = 42,
            FlightNumber = "J2-075",
            Status = FlightStatus.Cancelled
        };
        fakeUow.FlightToReturn = flight;

        var handler = CreateHandler(fakeUow);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new CancelFlightCommand(42), CancellationToken.None));

        Assert.Contains("artıq ləğv edilib", ex.Message);
    }

    [Fact]
    public async Task Handle_WhenFlightNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var fakeUow = new FakeUnitOfWork { FlightToReturn = null };
        var handler = CreateHandler(fakeUow);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new CancelFlightCommand(999), CancellationToken.None));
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
        public Flight? FlightToReturn { get; set; }
        public List<Booking> ActiveBookingsToReturn { get; } = [];

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IBookingRepository Bookings => new FakeBookingRepo(this);
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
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
        public Task<int> TryChangeStatusAtomicAsync(int flightId, FlightStatus expectedStatus, FlightStatus newStatus, DateTime updatedAtUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(uow.FlightToReturn?.Status == expectedStatus ? 1 : 0);

        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(uow.FlightToReturn?.Id == flightId ? uow.FlightToReturn : null);
        }

        public Task<IReadOnlyList<Application.DTOs.Flight.FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => Task.FromResult<FlightSeatMapData?>(null);
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Flight>>([]);
    }

    private sealed class FakeBookingRepo(FakeUnitOfWork uow) : FakeGenericRepo<Booking>, IBookingRepository
    {
        public Task<IReadOnlyList<Booking>> GetActiveBookingsByFlightIdAsync(int flightId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Booking>>(uow.ActiveBookingsToReturn);
        }

        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default) => Task.FromResult<Booking?>(null);
        public Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default) => Task.FromResult<Booking?>(null);
        public Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Booking>>([]);
        public Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Booking>>([]);
        public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class FakePaymentGateway : IPaymentGateway
    {
        public bool ReversalSucceeds { get; init; } = true;
        public bool ReverseWasCalled { get; private set; }
        public PaymentReversalRequest? LastReversalRequest { get; private set; }

        public Task<PaymentProcessResult> ProcessPaymentAsync(PaymentProcessRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PaymentProcessResult(true, "TX-SUCCESS", null));
        }

        public Task<PaymentReversalResult> ReverseAsync(PaymentReversalRequest request, CancellationToken cancellationToken = default)
        {
            ReverseWasCalled = true;
            LastReversalRequest = request;
            return Task.FromResult(new PaymentReversalResult(ReversalSucceeds, ReversalSucceeds ? null : "rejected"));
        }
    }
}
