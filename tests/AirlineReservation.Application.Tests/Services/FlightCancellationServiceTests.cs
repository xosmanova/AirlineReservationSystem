using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Application.Tests.Services;

public class FlightCancellationServiceTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private readonly FakeUnitOfWork _uow = new();
    private readonly FakePaymentGateway _gateway = new();
    private readonly FakeLogger<FlightCancellationService> _logger = new();

    private FlightCancellationService CreateService() =>
        new(_uow, _gateway, new FakeClock(new DateTimeOffset(NowUtc)), _logger);

    private static Flight CreateFlight(FlightStatus status = FlightStatus.Scheduled) =>
        new() { Id = 42, FlightNumber = "J2-075", Status = status };

    private static Booking CreateBooking(int id, decimal amount, string transactionReference = "TXN-1", bool withPayment = true)
    {
        var booking = new Booking
        {
            Id = id,
            PnrCode = $"PNR{id:000}",
            Status = BookingStatus.Confirmed,
            TotalAmount = amount,
            Tickets = [new Ticket { Id = id * 10, FlightId = 42, Price = amount }]
        };

        if (withPayment)
        {
            booking.Payment = new Payment
            {
                Id = id,
                Amount = amount,
                Status = PaymentStatus.Success,
                TransactionReference = transactionReference
            };
        }

        return booking;
    }

    [Fact]
    public async Task CancelAsync_SuccessfulRefund_CancelsEverything_AndMarksPaymentRefunded()
    {
        var flight = CreateFlight();
        var booking = CreateBooking(1, 250m, "TXN-OK");
        _uow.ActiveBookings.Add(booking);

        var outcome = await CreateService().CancelAsync(flight);

        Assert.Equal(FlightStatus.Cancelled, flight.Status);
        Assert.Equal(NowUtc, flight.UpdatedAt);
        Assert.Equal((FlightStatus.Scheduled, FlightStatus.Cancelled), Assert.Single(_uow.AtomicCalls));

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(250m, booking.RefundAmount);
        Assert.Equal(NowUtc, booking.CancelledAtUtc);
        Assert.All(booking.Tickets, t => Assert.True(t.IsCancelled));
        Assert.Equal(PaymentStatus.Refunded, booking.Payment!.Status);

        var reversal = Assert.Single(_gateway.Reversals);
        Assert.Equal("TXN-OK", reversal.Request.TransactionReference);
        Assert.Equal(250m, reversal.Request.Amount);

        Assert.Equal(new FlightCancellationOutcome(1, 0, 250m, NowUtc), outcome);
        Assert.True(_uow.Committed);
    }

    [Fact]
    public async Task CancelAsync_ReversesWithCancellationTokenNone_EvenWhenCallerTokenIsCancellable()
    {
        _uow.ActiveBookings.Add(CreateBooking(1, 100m));
        using var cts = new CancellationTokenSource();

        await CreateService().CancelAsync(CreateFlight(), cts.Token);

        var reversal = Assert.Single(_gateway.Reversals);
        Assert.False(reversal.Token.CanBeCanceled);
        Assert.False(_uow.CommitToken.CanBeCanceled);
    }

    [Fact]
    public async Task CancelAsync_WhenGatewayRejectsRefund_MarksRefundFailed_ButStillCancelsBookingAndFreesSeats()
    {
        var flight = CreateFlight();
        var failing = CreateBooking(1, 300m, "TXN-REJECT");
        var ok = CreateBooking(2, 200m, "TXN-OK");
        _uow.ActiveBookings.AddRange([failing, ok]);
        _gateway.RejectReferences.Add("TXN-REJECT");

        var outcome = await CreateService().CancelAsync(flight);

        Assert.Equal(PaymentStatus.RefundFailed, failing.Payment!.Status);
        Assert.NotEqual(PaymentStatus.Refunded, failing.Payment.Status);
        Assert.Equal(BookingStatus.Cancelled, failing.Status);
        Assert.All(failing.Tickets, t => Assert.True(t.IsCancelled));

        Assert.Equal(PaymentStatus.Refunded, ok.Payment!.Status);

        Assert.Equal(2, outcome.CancelledBookingsCount);
        Assert.Equal(1, outcome.RefundFailedCount);
        Assert.Equal(200m, outcome.TotalRefundedAmount); // the failed 300 is not reported as refunded
        Assert.True(_uow.Committed);
        Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("RefundFailed"));
    }

    [Fact]
    public async Task CancelAsync_WhenGatewayThrows_MarksRefundFailed_AndContinuesWithOtherBookings()
    {
        var throwing = CreateBooking(1, 120m, "TXN-THROW");
        var ok = CreateBooking(2, 80m, "TXN-OK");
        _uow.ActiveBookings.AddRange([throwing, ok]);
        _gateway.ThrowReferences.Add("TXN-THROW");

        var outcome = await CreateService().CancelAsync(CreateFlight());

        Assert.Equal(PaymentStatus.RefundFailed, throwing.Payment!.Status);
        Assert.Equal(PaymentStatus.Refunded, ok.Payment!.Status);
        Assert.Equal(1, outcome.RefundFailedCount);
        Assert.Equal(80m, outcome.TotalRefundedAmount);
        Assert.True(_uow.Committed);
    }

    [Fact]
    public async Task CancelAsync_PaymentWithoutTransactionReference_IsRefundFailed_WithoutCallingGateway()
    {
        var booking = CreateBooking(1, 90m, transactionReference: "");
        _uow.ActiveBookings.Add(booking);

        var outcome = await CreateService().CancelAsync(CreateFlight());

        Assert.Equal(PaymentStatus.RefundFailed, booking.Payment!.Status);
        Assert.Empty(_gateway.Reversals);
        Assert.Equal(1, outcome.RefundFailedCount);
    }

    [Fact]
    public async Task CancelAsync_BookingWithoutPayment_IsCancelled_WithoutGatewayCall()
    {
        var booking = CreateBooking(1, 60m, withPayment: false);
        _uow.ActiveBookings.Add(booking);

        var outcome = await CreateService().CancelAsync(CreateFlight());

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Empty(_gateway.Reversals);
        Assert.Equal(0, outcome.RefundFailedCount);
    }

    [Fact]
    public async Task CancelAsync_FlightAlreadyCancelled_ThrowsConflict_WithoutTransactionOrRefund()
    {
        _uow.ActiveBookings.Add(CreateBooking(1, 100m));

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateService().CancelAsync(CreateFlight(FlightStatus.Cancelled)));

        Assert.Contains("artıq ləğv edilib", ex.Message);
        Assert.False(_uow.TransactionStarted);
        Assert.Empty(_gateway.Reversals);
    }

    [Fact]
    public async Task CancelAsync_DepartedOrLandedFlight_ThrowsConflict_WithoutTransactionOrRefund()
    {
        _uow.ActiveBookings.Add(CreateBooking(1, 100m));

        foreach (var status in new[] { FlightStatus.Departed, FlightStatus.Landed })
        {
            var flight = CreateFlight(status);

            await Assert.ThrowsAsync<ConflictException>(() => CreateService().CancelAsync(flight));

            Assert.Equal(status, flight.Status);
        }

        Assert.False(_uow.TransactionStarted);
        Assert.Empty(_uow.AtomicCalls);
        Assert.Empty(_gateway.Reversals);
    }

    [Fact]
    public async Task CancelAsync_FromBoarding_ClaimsFromTheCheckedStatus()
    {
        await CreateService().CancelAsync(CreateFlight(FlightStatus.Boarding));

        Assert.Equal((FlightStatus.Boarding, FlightStatus.Cancelled), Assert.Single(_uow.AtomicCalls));
    }

    [Fact]
    public async Task CancelAsync_WhenParallelRequestCancelledFirst_ThrowsConflict_AndSendsNoRefund()
    {
        _uow.AtomicResult = 0; // the conditional UPDATE found a different status (parallel cancel or status change)
        _uow.ActiveBookings.Add(CreateBooking(1, 100m));

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().CancelAsync(CreateFlight()));

        Assert.Empty(_gateway.Reversals);
        Assert.True(_uow.RolledBack);
        Assert.False(_uow.Committed);
    }

    [Fact]
    public async Task CancelAsync_BookingCancelledByCustomerMeanwhile_IsSkipped_NotRefundedTwice()
    {
        var alreadyCancelled = CreateBooking(1, 100m, "TXN-CUSTOMER");
        var active = CreateBooking(2, 50m, "TXN-OK");
        _uow.ActiveBookings.AddRange([alreadyCancelled, active]);
        _uow.LostBookingClaims.Add(1);

        var outcome = await CreateService().CancelAsync(CreateFlight());

        Assert.Equal(PaymentStatus.Success, alreadyCancelled.Payment!.Status); // untouched here
        var reversal = Assert.Single(_gateway.Reversals);
        Assert.Equal("TXN-OK", reversal.Request.TransactionReference);
        Assert.Equal(1, outcome.CancelledBookingsCount);
    }

    [Fact]
    public async Task CancelAsync_WhenCommitFailsAfterRefunds_RollsBack_LogsCritical_AndRethrows()
    {
        _uow.ActiveBookings.Add(CreateBooking(1, 100m, "TXN-SENT"));
        _uow.CommitException = new InvalidOperationException("db down");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CancelAsync(CreateFlight()));

        Assert.Equal("db down", ex.Message);
        Assert.True(_uow.RolledBack);
        Assert.Contains(_logger.Entries, e => e.Level == LogLevel.Critical && e.Message.Contains("TXN-SENT"));
    }

    [Fact]
    public async Task CancelAsync_WhenCommitFailsBeforeAnyRefund_DoesNotLogCritical()
    {
        _uow.CommitException = new InvalidOperationException("db down");

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().CancelAsync(CreateFlight()));

        Assert.True(_uow.RolledBack);
        Assert.DoesNotContain(_logger.Entries, e => e.Level == LogLevel.Critical);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }

    private sealed class FakePaymentGateway : IPaymentGateway
    {
        public List<(PaymentReversalRequest Request, CancellationToken Token)> Reversals { get; } = [];
        public HashSet<string> RejectReferences { get; } = [];
        public HashSet<string> ThrowReferences { get; } = [];

        public Task<PaymentProcessResult> ProcessPaymentAsync(PaymentProcessRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PaymentReversalResult> ReverseAsync(PaymentReversalRequest request, CancellationToken cancellationToken = default)
        {
            if (ThrowReferences.Contains(request.TransactionReference))
            {
                throw new HttpRequestException("gateway timeout");
            }

            Reversals.Add((request, cancellationToken));
            return Task.FromResult(RejectReferences.Contains(request.TransactionReference)
                ? new PaymentReversalResult(false, "rejected")
                : new PaymentReversalResult(true, null));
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
        public List<Booking> ActiveBookings { get; } = [];
        public HashSet<int> LostBookingClaims { get; } = [];
        public int AtomicResult { get; set; } = 1;
        public List<(FlightStatus Expected, FlightStatus New)> AtomicCalls { get; } = [];
        public Exception? CommitException { get; set; }
        public bool TransactionStarted { get; private set; }
        public bool Committed { get; private set; }
        public bool RolledBack { get; private set; }
        public CancellationToken CommitToken { get; private set; }

        public IFlightRepository Flights => new FakeFlightRepo(this);
        public IBookingRepository Bookings => new FakeBookingRepo(this);
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default)
        {
            TransactionStarted = true;
            return Task.CompletedTask;
        }

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default)
        {
            CommitToken = cancellationToken;
            if (CommitException != null)
            {
                throw CommitException;
            }

            Committed = true;
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
        {
            RolledBack = true;
            return Task.CompletedTask;
        }

        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepo(FakeUnitOfWork uow) : FakeGenericRepo<Flight>, IFlightRepository
    {
        public Task<int> TryChangeStatusAtomicAsync(int flightId, FlightStatus expectedStatus, FlightStatus newStatus, DateTime updatedAtUtc, CancellationToken cancellationToken = default)
        {
            uow.AtomicCalls.Add((expectedStatus, newStatus));
            return Task.FromResult(uow.AtomicResult);
        }

        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Application.DTOs.Flight.FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class FakeBookingRepo(FakeUnitOfWork uow) : FakeGenericRepo<Booking>, IBookingRepository
    {
        public Task<IReadOnlyList<Booking>> GetActiveBookingsByFlightIdAsync(int flightId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Booking>>(uow.ActiveBookings);

        public Task<int> CancelBookingAtomicAsync(int bookingId, decimal refundAmount, DateTime cancelledAtUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(uow.LostBookingClaims.Contains(bookingId) ? 0 : 1);

        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
