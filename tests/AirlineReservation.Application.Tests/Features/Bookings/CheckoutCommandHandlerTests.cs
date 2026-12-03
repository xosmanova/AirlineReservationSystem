using System.Linq.Expressions;
using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Generators;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Bookings.Commands.Checkout;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Specifications;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Bookings;

public class CheckoutCommandHandlerTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TestUserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static FlightSeatMapData CreateSeatMapData(
        int flightId = 100,
        FlightStatus status = FlightStatus.Scheduled,
        int hoursUntilDeparture = 48,
        decimal basePrice = 100.00m,
        IReadOnlySet<int>? occupiedSeatIds = null,
        int durationHours = 3,
        string flightNumber = "J2100")
    {
        var seats = new List<SeatMapSeatItem>
        {
            new(101, 1, "1A", 1, "A", SeatClass.Business, 2.0m, true, false, false),
            new(102, 1, "1B", 1, "B", SeatClass.Business, 2.0m, false, false, false),
            new(103, 1, "1C", 1, "C", SeatClass.Business, 2.0m, false, true, false),
            new(104, 1, "12A", 12, "A", SeatClass.Economy, 1.0m, true, false, false),
            new(105, 1, "12B", 12, "B", SeatClass.Economy, 1.0m, false, false, false)
        };

        var departureUtc = FixedUtcNow.UtcDateTime.AddHours(hoursUntilDeparture);
        var arrivalUtc = departureUtc.AddHours(durationHours);

        return new FlightSeatMapData(
            FlightId: flightId,
            FlightNumber: flightNumber,
            AirlineName: "AZAL",
            AircraftId: 1,
            AircraftModel: "Airbus A320",
            BasePrice: basePrice,
            DepartureTimeUtc: departureUtc,
            Status: status,
            Seats: seats,
            OccupiedSeatIds: occupiedSeatIds ?? new HashSet<int>(),
            ArrivalTimeUtc: arrivalUtc);
    }

    private static CheckoutCommand CreateValidCommand(int flightId = 100, List<int>? seatIds = null)
    {
        var chosenSeats = seatIds ?? [104, 105];
        return new CheckoutCommand
        {
            FlightId = flightId,
            UserId = TestUserId,
            Passengers = chosenSeats.Select((sid, i) => new CheckoutPassengerDto
            {
                FirstName = $"Passenger{i + 1}",
                LastName = "Aliyev",
                PassportNumber = $"C{i + 1:D8}",
                DateOfBirth = new DateTime(1995, 5, 20),
                SeatId = sid
            }).ToList(),
            Contact = new CheckoutContactDto
            {
                Email = "passenger@example.com",
                PhoneNumber = "+994501234567"
            },
            Card = new CardPaymentDto
            {
                CardNumber = "4111111111111111",
                CardHolderName = "PASSENGER ALIYEV",
                ExpiryMonthYear = "12/28",
                Cvv = "123"
            }
        };
    }

    #region Fakes

    private sealed class FakePaymentGateway : IPaymentGateway
    {
        public bool ShouldSucceed { get; set; } = true;
        public string? FailureMessage { get; set; }
        public PaymentProcessRequest? LastRequest { get; private set; }
        public bool ReverseCalled { get; private set; }
        public PaymentReversalRequest? LastReversalRequest { get; private set; }
        public Exception? ExceptionToThrow { get; set; }
        public bool ReverseShouldThrow { get; set; }
        public Action? OnProcessPayment { get; set; }

        public Task<PaymentProcessResult> ProcessPaymentAsync(PaymentProcessRequest request, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            OnProcessPayment?.Invoke();
            if (ExceptionToThrow != null)
            {
                throw ExceptionToThrow;
            }

            if (ShouldSucceed)
            {
                return Task.FromResult(new PaymentProcessResult(true, "TXN-123456", null));
            }

            return Task.FromResult(new PaymentProcessResult(false, null, FailureMessage ?? "Card declined"));
        }

        public Task<PaymentReversalResult> ReverseAsync(PaymentReversalRequest request, CancellationToken cancellationToken = default)
        {
            ReverseCalled = true;
            LastReversalRequest = request;
            if (ReverseShouldThrow)
            {
                throw new InvalidOperationException("Upstream bank reversal communication failure.");
            }
            return Task.FromResult(new PaymentReversalResult(true, null));
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public IFlightRepository Flights { get; }
        public ISeatRepository Seats { get; }
        public ISeatHoldRepository SeatHolds { get; }
        public IBookingRepository Bookings { get; }
        public FakeBookingRepository BookingRepo => (FakeBookingRepository)Bookings;
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();

        public bool TransactionStarted { get; private set; }
        public bool TransactionCommitted { get; private set; }
        public bool TransactionRolledBack { get; private set; }
        public bool ThrowUniqueConstraintOnCommit { get; set; }
        public string? UniqueConstraintIndexName { get; set; }

        public FakeUnitOfWork(
            IFlightRepository flightRepo,
            ISeatRepository seatRepo,
            ISeatHoldRepository seatHoldRepo,
            IBookingRepository bookingRepo)
        {
            Flights = flightRepo;
            Seats = seatRepo;
            SeatHolds = seatHoldRepo;
            Bookings = bookingRepo;
        }

        public Task BeginTransactionAsync(CancellationToken ct = default)
        {
            TransactionStarted = true;
            return Task.CompletedTask;
        }

        public Task CommitTransactionAsync(CancellationToken ct = default)
        {
            if (ThrowUniqueConstraintOnCommit)
            {
                TransactionRolledBack = true;
                throw new UniqueConstraintViolationException("Violation of UNIQUE KEY constraint.", null!, UniqueConstraintIndexName);
            }

            TransactionCommitted = true;
            return Task.CompletedTask;
        }

        public Task RollbackTransactionAsync(CancellationToken ct = default)
        {
            TransactionRolledBack = true;
            return Task.CompletedTask;
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();

        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepository(FlightSeatMapData? seatMapData) : IFlightRepository
    {
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken ct = default)
            => Task.FromResult(seatMapData != null && seatMapData.FlightId == flightId ? seatMapData : null);

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(int d, int a, DateTime s, DateTime e, DateTime now, int pc = 1, decimal? min = null, decimal? max = null, int? al = null, int? st = null, string? sb = null, string? sd = null, int p = 1, int ps = 10, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Flight?> GetFlightWithDetailsAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Flight?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> FindAsync(Expression<Func<Flight, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Flight?> FirstOrDefaultAsync(Expression<Func<Flight, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Flight, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Flight, bool>>? predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Flight> AddAsync(Flight entity, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(Flight entity) { }
        public void Delete(Flight entity) { }
        public void DeleteRange(IEnumerable<Flight> entities) { }
    }

    private sealed class FakeSeatRepository(IReadOnlyList<Seat> seats) : ISeatRepository
    {
        public Task<IReadOnlyList<Seat>> FindAsync(Expression<Func<Seat, bool>> predicate, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<Seat>>(seats.Where(predicate.Compile()).ToList());

        public Task<IReadOnlyList<Seat>> GetSeatsByAircraftIdAsync(int aircraftId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<int>> GetOccupiedSeatIdsForFlightAsync(int flightId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<int>> GetActiveOccupiedSeatIdsForFlightAsync(int flightId, IReadOnlyCollection<int> seatIds, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<int>>([]);
        public Task<IReadOnlyList<Seat>> GetSeatsWithStatusForFlightAsync(int flightId, int aircraftId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Seat?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Seat>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Seat?> FirstOrDefaultAsync(Expression<Func<Seat, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Seat, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Seat, bool>>? predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Seat> AddAsync(Seat entity, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Seat> entities, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(Seat entity) { }
        public void Delete(Seat entity) { }
        public void DeleteRange(IEnumerable<Seat> entities) { }
    }

    private sealed class FakeSeatHoldRepository : ISeatHoldRepository
    {
        public List<SeatHold> ActiveHolds { get; set; } = [];
        public bool HoldsReleased { get; private set; }

        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsForFlightAsync(int flightId, Guid userId, DateTime utcNow, CancellationToken ct = default)
        {
            var userHolds = ActiveHolds
                .Where(h => h.FlightId == flightId && h.UserId == userId && h.ExpiresAtUtc > utcNow)
                .ToList();
            return Task.FromResult<IReadOnlyList<SeatHold>>(userHolds);
        }

        public Task<IReadOnlyList<SeatHold>> GetUserAllHoldsForFlightAsync(int flightId, Guid userId, CancellationToken ct = default)
        {
            var userHolds = ActiveHolds
                .Where(h => h.FlightId == flightId && h.UserId == userId)
                .ToList();
            return Task.FromResult<IReadOnlyList<SeatHold>>(userHolds);
        }

        public Task<int> ClaimHoldsAsync(int flightId, Guid userId, IReadOnlyCollection<int> holdIds, CancellationToken ct = default)
        {
            HoldsReleased = true;
            int removed = ActiveHolds.RemoveAll(h => h.FlightId == flightId && h.UserId == userId && holdIds.Contains(h.Id));
            return Task.FromResult(removed);
        }

        public Task<int> ReleaseUserHoldsForFlightAsync(int flightId, Guid userId, CancellationToken ct = default)
        {
            HoldsReleased = true;
            int removed = ActiveHolds.RemoveAll(h => h.FlightId == flightId && h.UserId == userId);
            return Task.FromResult(removed);
        }

        public Task<IReadOnlyList<SeatHold>> GetActiveHoldsByFlightIdAsync(int flightId, DateTime utcNow, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<SeatHold>> GetUserActiveHoldsAsync(Guid userId, DateTime utcNow, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlySet<int>> GetActiveHeldSeatIdsForFlightAsync(int flightId, DateTime utcNow, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> ReleaseOtherFlightHoldsForUserAsync(int currentFlightId, Guid userId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> DeleteExpiredHoldsForSeatsAsync(int flightId, IReadOnlyCollection<int> seatIds, DateTime utcNow, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> DeleteAllExpiredHoldsAsync(DateTime utcNow, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<SeatHold> holds, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public List<Booking> SavedBookings { get; } = [];
        public List<Ticket> ExistingTickets { get; } = [];
        public Func<string, bool>? CustomPnrExists { get; set; }
        public Exception? ThrowOnAdd { get; set; }

        public Task<ActivePassportFlightConflict?> FindConflictingActiveTicketAsync(
            int targetFlightId,
            IReadOnlyCollection<string> normalizedPassports,
            DateTime windowStartUtc,
            DateTime windowEndUtc,
            CancellationToken ct = default)
        {
            var passportSet = normalizedPassports.ToHashSet(StringComparer.Ordinal);
            var allTickets = ExistingTickets.Concat(SavedBookings.SelectMany(b => b.Tickets));

            var conflict = allTickets
                .Where(TicketSpecifications.IsActiveCompiled)
                .Where(t =>
                    t.Booking.Status == BookingStatus.Confirmed ||
                    t.Booking.Status == BookingStatus.Completed)
                .Where(t => t.Passenger != null &&
                    passportSet.Contains(PassportNumberHelper.Normalize(t.Passenger.PassportNumber)))
                .Where(t => t.Flight != null && (
                    t.FlightId == targetFlightId ||
                    (t.Flight.DepartureTimeUtc < windowEndUtc && windowStartUtc < t.Flight.ArrivalTimeUtc)))
                .Select(t => new ActivePassportFlightConflict(
                    PassportNumberHelper.Normalize(t.Passenger.PassportNumber),
                    t.Flight.FlightNumber,
                    t.Flight.DepartureTimeUtc))
                .FirstOrDefault();

            return Task.FromResult(conflict);
        }

        public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken ct = default)
        {
            if (CustomPnrExists != null)
            {
                return Task.FromResult(CustomPnrExists(pnrCode));
            }
            return Task.FromResult(SavedBookings.Any(b => b.PnrCode == pnrCode));
        }

        public Task<Booking> AddAsync(Booking entity, CancellationToken ct = default)
        {
            if (ThrowOnAdd != null)
            {
                throw ThrowOnAdd;
            }
            entity.Id = SavedBookings.Count + 1;
            SavedBookings.Add(entity);
            return Task.FromResult(entity);
        }

        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Booking?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> FindAsync(Expression<Func<Booking, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Booking?> FirstOrDefaultAsync(Expression<Func<Booking, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Booking, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Booking, bool>>? predicate = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Booking> entities, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(Booking entity) { }
        public void Delete(Booking entity) { }
        public void DeleteRange(IEnumerable<Booking> entities) { }
    }

    #endregion

    [Fact]
    public async Task Handle_ValidRequestWithActiveHolds_CompletesBookingSuccessfully()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var pnrGenerator = new PnrGenerator();
        var paymentGateway = new FakePaymentGateway();

        var flightRepo = new FakeFlightRepository(seatMap);
        var seatRepo = new FakeSeatRepository([]);
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) },
                new SeatHold { FlightId = 100, SeatId = 105, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository();
        var uow = new FakeUnitOfWork(flightRepo, seatRepo, holdRepo, bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, pnrGenerator, paymentGateway, clock);
        var command = CreateValidCommand(100, [104, 105]);

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(6, response.Data.PnrCode.Length);
        Assert.Equal("Confirmed", response.Data.Status);
        Assert.True(response.Data.TotalAmount > 0);

        Assert.True(uow.TransactionStarted);
        Assert.True(uow.TransactionCommitted);
        Assert.True(holdRepo.HoldsReleased);

        Assert.Single(bookingRepo.SavedBookings);
        var savedBooking = bookingRepo.SavedBookings[0];
        Assert.Equal(response.Data.PnrCode, savedBooking.PnrCode);
        Assert.Equal(TestUserId, savedBooking.UserId);
        Assert.Equal(BookingStatus.Confirmed, savedBooking.Status);
        Assert.Equal(2, savedBooking.Tickets.Count);
        Assert.NotNull(savedBooking.Payment);
        Assert.Equal(PaymentStatus.Success, savedBooking.Payment.Status);

        foreach (var ticket in savedBooking.Tickets)
        {
            Assert.StartsWith($"{savedBooking.PnrCode}-", ticket.TicketNumber);
            Assert.False(ticket.IsCancelled);
            Assert.NotNull(ticket.Passenger);
        }
    }

    [Fact]
    public async Task Handle_FlightNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(null),
            new FakeSeatRepository([]),
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(999);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_FlightNotSellable_Cancelled_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100, status: FlightStatus.Cancelled);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("not sellable", ex.Message);
    }

    [Fact]
    public async Task Handle_FlightNotSellable_DepartureInPast_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100, hoursUntilDeparture: -2);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("not sellable", ex.Message);
    }

    [Fact]
    public async Task Handle_SeatNotFoundAnywhere_ThrowsNotFoundException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]), // Not found in DB either
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100, [9999]); // Seat 9999 does not exist

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_SeatBelongsToDifferentAircraft_ThrowsBadRequestException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var otherSeat = new Seat { Id = 888, AircraftId = 2, SeatNumber = "30A" };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([otherSeat]),
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100, [888]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("do not belong to flight", ex.Message);
    }

    [Fact]
    public async Task Handle_SeatAlreadyOccupied_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100, occupiedSeatIds: new HashSet<int> { 104 });
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            new FakeSeatHoldRepository(),
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("already occupied", ex.Message);
    }

    [Fact]
    public async Task Handle_UserLacksActiveHold_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var holdRepo = new FakeSeatHoldRepository
        {
            // Holds held by ANOTHER user, not TestUserId
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = OtherUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Active seat hold required", ex.Message);
    }

    [Fact]
    public async Task Handle_UserHoldExpired_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var holdRepo = new FakeSeatHoldRepository
        {
            // Hold expired 1 minute ago
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(-1) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), new FakePaymentGateway(), clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("expired", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Handle_PaymentDeclined_ThrowsBadRequestException_AndRollsBack()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway { ShouldSucceed = false, FailureMessage = "Insufficient funds" };
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Insufficient funds", ex.Message);
        Assert.False(uow.TransactionCommitted);
    }

    [Fact]
    public async Task Handle_UniqueConstraintCollisionOnCommit_ThrowsConflictException()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository())
        {
            ThrowUniqueConstraintOnCommit = true,
            UniqueConstraintIndexName = DatabaseIndexNames.TicketFlightSeatUnique
        };

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("One or more selected seats were just booked by another transaction", ex.Message);
        Assert.True(uow.TransactionRolledBack);
        Assert.True(paymentGateway.ReverseCalled);
        Assert.NotNull(paymentGateway.LastReversalRequest);
        Assert.Equal(132.00m, paymentGateway.LastReversalRequest.Amount);
    }

    [Fact]
    public async Task Handle_PnrCollisionOnCommit_WithPnrIndexName_ThrowsPnrCollisionException_AndReversesPayment()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository())
        {
            ThrowUniqueConstraintOnCommit = true,
            UniqueConstraintIndexName = "IX_Bookings_PnrCode"
        };

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("PNR collision", ex.Message);
        Assert.True(uow.TransactionRolledBack);
        Assert.True(paymentGateway.ReverseCalled);
    }

    private sealed class SequencePnrGenerator(params string[] pnrSequence) : IPnrGenerator
    {
        private int _index;
        public string Generate()
        {
            if (pnrSequence.Length == 0) return "ABC123";
            var result = pnrSequence[Math.Min(_index, pnrSequence.Length - 1)];
            _index++;
            return result;
        }
    }

    [Fact]
    public async Task Handle_PnrCollisionBeforePayment_RetriesAndSucceeds_WhenCandidateBecomesUnique()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository
        {
            CustomPnrExists = pnr => pnr == "COLL01" // "COLL01" is taken, "FREE02" is free
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var pnrGenerator = new SequencePnrGenerator("COLL01", "FREE02");
        var handler = new CheckoutCommandHandler(uow, pricingService, pnrGenerator, paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal("FREE02", result.Data!.PnrCode);
        Assert.True(uow.TransactionCommitted);
    }

    [Fact]
    public async Task Handle_PnrExhaustionBeforePayment_ThrowsConflictException_WithoutCharging()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository
        {
            CustomPnrExists = _ => true // all PNR candidates are taken
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Failed to generate a unique PNR", ex.Message);
        Assert.Null(paymentGateway.LastRequest); // NEVER charged
        Assert.True(uow.TransactionRolledBack);
    }

    [Fact]
    public async Task Handle_PassengerSeatsMismatchWithHeldSeats_ThrowsConflictException_WithoutCharging()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            // Holds seat 104
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        // Command requests seat 105 instead of 104
        var command = CreateValidCommand(100, [105]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Passenger seats must match your held seats", ex.Message);
        Assert.Null(paymentGateway.LastRequest); // NEVER charged
        Assert.True(uow.TransactionRolledBack);
    }

    [Fact]
    public async Task Handle_ExpectedTotalAmountMismatch_ThrowsConflictException_WithoutCharging()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);
        command.ExpectedTotalAmount = 50.00m; // actual price is 120.00m

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("PriceChanged", ex.Message);
        Assert.Null(paymentGateway.LastRequest); // NEVER charged
        Assert.True(uow.TransactionRolledBack);
    }

    private sealed class FakeLogger<T> : ILogger<T>
    {
        public List<string> LoggedMessages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var msg = formatter(state, exception);
            if (exception != null)
            {
                msg += " " + exception.Message;
            }
            LoggedMessages.Add(msg);
        }
    }

    [Fact]
    public async Task Handle_WhenGatewayThrowsException_AttemptsReversalRollsBackAndThrowsBadGateway()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway
        {
            ExceptionToThrow = new TimeoutException("Bank communication timed out.")
        };
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository());

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BadGatewayException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Payment status unknown", ex.Message);
        Assert.True(uow.TransactionRolledBack);
        Assert.True(paymentGateway.ReverseCalled);
        Assert.NotNull(paymentGateway.LastReversalRequest);
        Assert.StartsWith("ORD-", paymentGateway.LastReversalRequest.TransactionReference);
    }

    [Fact]
    public async Task Handle_WhenPostPaymentUniqueConstraintHasNullIndexName_RollsBackReversesAndThrowsGenericConflict()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository())
        {
            ThrowUniqueConstraintOnCommit = true,
            UniqueConstraintIndexName = null // Non-English or unrecognized SQL error
        };

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("A database conflict occurred while finalizing your booking", ex.Message);
        Assert.True(uow.TransactionRolledBack);
        Assert.True(paymentGateway.ReverseCalled);
    }

    [Fact]
    public async Task Handle_WhenPostPaymentThrowsAndReverseFails_LogsWithoutCardData()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway
        {
            ReverseShouldThrow = true
        };
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            new FakeBookingRepository())
        {
            ThrowUniqueConstraintOnCommit = true,
            UniqueConstraintIndexName = DatabaseIndexNames.TicketFlightSeatUnique
        };

        var logger = new FakeLogger<CheckoutCommandHandler>();
        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock, logger);
        var command = CreateValidCommand(100, [104]);
        command.Card.CardNumber = "4111222233334444";
        command.Card.Cvv = "987";

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.True(paymentGateway.ReverseCalled);
        Assert.NotEmpty(logger.LoggedMessages);

        foreach (var log in logger.LoggedMessages)
        {
            Assert.DoesNotContain("4111222233334444", log);
            Assert.DoesNotContain("987", log);
            Assert.Contains("TXN-123456", log); // references logged
        }
    }

    [Fact]
    public async Task Handle_WhenClientCancelsAfterCharge_StillPersistsBooking()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        using var cts = new CancellationTokenSource();
        var paymentGateway = new FakePaymentGateway
        {
            OnProcessPayment = () => cts.Cancel() // simulate client disconnecting right after card is charged
        };
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository();
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);

        // Act
        var response = await handler.Handle(command, cts.Token);

        // Assert
        Assert.True(cts.IsCancellationRequested);
        Assert.NotNull(response);
        Assert.True(response.Success);
        Assert.True(uow.TransactionCommitted);
        Assert.Single(bookingRepo.SavedBookings);
    }

    [Fact]
    public async Task Handle_SuccessfulBooking_TicketPriceMatchesPricingServiceCalculation()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { FlightId = 100, SeatId = 101, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }, // Business seat (multiplier 2.0)
                new SeatHold { FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }  // Economy seat (multiplier 1.0)
            ]
        };
        var bookingRepo = new FakeBookingRepository();
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [101, 104]);

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(response.Success);
        var booking = bookingRepo.SavedBookings[0];
        var seat101Item = seatMap.Seats.First(s => s.Id == 101);
        var seat104Item = seatMap.Seats.First(s => s.Id == 104);
        var seat101Breakdown = pricingService.CalculateSeatPrice(new SeatPricingInput(seatMap.BasePrice, seat101Item.BasePriceMultiplier, seat101Item.IsWindow, seat101Item.IsAisle, seatMap.DepartureTimeUtc));
        var seat104Breakdown = pricingService.CalculateSeatPrice(new SeatPricingInput(seatMap.BasePrice, seat104Item.BasePriceMultiplier, seat104Item.IsWindow, seat104Item.IsAisle, seatMap.DepartureTimeUtc));

        var ticket101 = booking.Tickets.First(t => t.SeatId == 101);
        var ticket104 = booking.Tickets.First(t => t.SeatId == 104);

        Assert.Equal(seat101Breakdown.FinalPrice, ticket101.Price);
        Assert.Equal(seat104Breakdown.FinalPrice, ticket104.Price);
        Assert.Equal(seat101Breakdown.FinalPrice + seat104Breakdown.FinalPrice, booking.TotalAmount);
    }

    [Fact]
    public async Task Handle_CheckoutWithHeavyBaggageAndVegetarianMeal_CalculatesAncillariesCorrectly()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { Id = 1, FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository();
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);
        command.Passengers[0].Gender = "Female";
        command.Passengers[0].BaggageOption = "Heavy32"; // +45 AZN
        command.Passengers[0].MealOption = "Vegetarian";  // +18 AZN

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(response.Success);
        var booking = bookingRepo.SavedBookings[0];
        var ticket = Assert.Single(booking.Tickets);
        Assert.Equal("Heavy32", ticket.BaggageOption);
        Assert.Equal("Vegetarian", ticket.MealOption);
        Assert.Equal("Female", ticket.Passenger.Gender);

        var seat104Item = seatMap.Seats.First(s => s.Id == 104);
        var seat104Breakdown = pricingService.CalculateSeatPrice(new SeatPricingInput(seatMap.BasePrice, seat104Item.BasePriceMultiplier, seat104Item.IsWindow, seat104Item.IsAisle, seatMap.DepartureTimeUtc));

        decimal expectedTotal = seat104Breakdown.FinalPrice + 45.00m + 18.00m;
        Assert.Equal(expectedTotal, ticket.Price);
        Assert.Equal(expectedTotal, booking.TotalAmount);
    }

    [Fact]
    public async Task Handle_CheckoutWithBlackFridayPromoCode_AppliesTenPercentDiscountCorrectly()
    {
        // Arrange
        var seatMap = CreateSeatMapData(100);
        var clock = new FakeClock(FixedUtcNow);
        var pricingService = new PricingService(new PricingSettings(), clock);
        var paymentGateway = new FakePaymentGateway();
        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds =
            [
                new SeatHold { Id = 1, FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }
            ]
        };
        var bookingRepo = new FakeBookingRepository();
        var uow = new FakeUnitOfWork(
            new FakeFlightRepository(seatMap),
            new FakeSeatRepository([]),
            holdRepo,
            bookingRepo);

        var handler = new CheckoutCommandHandler(uow, pricingService, new PnrGenerator(), paymentGateway, clock);
        var command = CreateValidCommand(100, [104]);
        command.PromoCode = "BLACKFRIDAY";

        var seat104Item = seatMap.Seats.First(s => s.Id == 104);
        var seat104Breakdown = pricingService.CalculateSeatPrice(new SeatPricingInput(seatMap.BasePrice, seat104Item.BasePriceMultiplier, seat104Item.IsWindow, seat104Item.IsAisle, seatMap.DepartureTimeUtc));
        decimal discountedPrice = Math.Round(seat104Breakdown.FinalPrice * 0.90m, 2);
        command.ExpectedTotalAmount = discountedPrice;

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(response.Success);
        var booking = bookingRepo.SavedBookings[0];
        var ticket = Assert.Single(booking.Tickets);
        Assert.Equal(discountedPrice, ticket.Price);
        Assert.Equal(discountedPrice, booking.TotalAmount);
    }

    private static Ticket CreateSeededTicket(
        int flightId,
        string flightNumber,
        DateTime depUtc,
        DateTime arrUtc,
        string passport,
        BookingStatus bookingStatus = BookingStatus.Confirmed,
        bool isCancelled = false)
    {
        var booking = new Booking
        {
            Id = 500,
            PnrCode = "EXIST1",
            UserId = OtherUserId,
            Status = bookingStatus
        };

        return new Ticket
        {
            Id = 500,
            FlightId = flightId,
            Flight = new Flight
            {
                Id = flightId,
                FlightNumber = flightNumber,
                DepartureTimeUtc = depUtc,
                ArrivalTimeUtc = arrUtc
            },
            Booking = booking,
            Passenger = new Passenger
            {
                FirstName = "Existing",
                LastName = "Traveler",
                PassportNumber = passport
            },
            IsCancelled = isCancelled,
            IsDeleted = false
        };
    }

    [Fact]
    public async Task Handle_SameFlightActiveTicketForPassport_ThrowsConflictWithoutCallingGateway()
    {
        // Arrange
        var seatMap = CreateSeatMapData(flightId: 100, hoursUntilDeparture: 48, durationHours: 3, flightNumber: "J2100");
        var clock = new FakeClock(FixedUtcNow);
        var paymentGateway = new FakePaymentGateway();
        var bookingRepo = new FakeBookingRepository();
        bookingRepo.ExistingTickets.Add(CreateSeededTicket(
            flightId: 100,
            flightNumber: "J2100",
            depUtc: seatMap.DepartureTimeUtc,
            arrUtc: seatMap.ArrivalTimeUtc!.Value,
            passport: "AZE123456"));

        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds = [new SeatHold { Id = 1, FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }]
        };
        var uow = new FakeUnitOfWork(new FakeFlightRepository(seatMap), new FakeSeatRepository([]), holdRepo, bookingRepo);
        var handler = new CheckoutCommandHandler(uow, new PricingService(new PricingSettings(), clock), new PnrGenerator(), paymentGateway, clock);

        var command = CreateValidCommand(100, [104]);
        command.Passengers[0].FirstName = "Əli";
        command.Passengers[0].LastName = "Məmmədov";
        command.Passengers[0].PassportNumber = " aze 123-456 ";

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("Əli Məmmədov", ex.Message);
        Assert.Contains("J2100", ex.Message);
        Assert.Contains("artıq aktiv bilet var", ex.Message);
        Assert.Null(paymentGateway.LastRequest);
        Assert.True(uow.TransactionRolledBack);
    }

    [Fact]
    public async Task Handle_OverlappingFlightForSamePassport_ThrowsConflictWithoutCallingGateway()
    {
        // Arrange: Existing flight 48..51h, new flight 49..52h (direct overlap)
        var seatMap = CreateSeatMapData(flightId: 200, hoursUntilDeparture: 49, durationHours: 3, flightNumber: "TK300");
        var clock = new FakeClock(FixedUtcNow);
        var paymentGateway = new FakePaymentGateway();
        var bookingRepo = new FakeBookingRepository();
        var existingDep = FixedUtcNow.UtcDateTime.AddHours(48);
        bookingRepo.ExistingTickets.Add(CreateSeededTicket(
            flightId: 100,
            flightNumber: "J2100",
            depUtc: existingDep,
            arrUtc: existingDep.AddHours(3),
            passport: "AZE123456"));

        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds = [new SeatHold { Id = 1, FlightId = 200, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }]
        };
        var uow = new FakeUnitOfWork(new FakeFlightRepository(seatMap), new FakeSeatRepository([]), holdRepo, bookingRepo);
        var handler = new CheckoutCommandHandler(uow, new PricingService(new PricingSettings(), clock), new PnrGenerator(), paymentGateway, clock);

        var command = CreateValidCommand(200, [104]);
        command.Passengers[0].PassportNumber = "AZE123456";

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("J2100", ex.Message);
        Assert.Null(paymentGateway.LastRequest);
        Assert.True(uow.TransactionRolledBack);
    }

    [Fact]
    public async Task Handle_WithinTwoHourBuffer_OneHourGap_ThrowsConflictWithoutCallingGateway()
    {
        // Arrange: Existing flight ends at +51h, new flight departs at +52h (1h gap < 2h buffer)
        var seatMap = CreateSeatMapData(flightId: 201, hoursUntilDeparture: 52, durationHours: 3, flightNumber: "LH400");
        var clock = new FakeClock(FixedUtcNow);
        var paymentGateway = new FakePaymentGateway();
        var bookingRepo = new FakeBookingRepository();
        var existingDep = FixedUtcNow.UtcDateTime.AddHours(48);
        bookingRepo.ExistingTickets.Add(CreateSeededTicket(
            flightId: 100,
            flightNumber: "J2100",
            depUtc: existingDep,
            arrUtc: existingDep.AddHours(3),
            passport: "AZE123456"));

        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds = [new SeatHold { Id = 1, FlightId = 201, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }]
        };
        var uow = new FakeUnitOfWork(new FakeFlightRepository(seatMap), new FakeSeatRepository([]), holdRepo, bookingRepo);
        var handler = new CheckoutCommandHandler(uow, new PricingService(new PricingSettings(), clock), new PnrGenerator(), paymentGateway, clock);

        var command = CreateValidCommand(201, [104]);
        command.Passengers[0].PassportNumber = "AZE123456";

        // Act & Assert
        var ex = await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Contains("J2100", ex.Message);
        Assert.Null(paymentGateway.LastRequest);
        Assert.True(uow.TransactionRolledBack);
    }

    [Fact]
    public async Task Handle_MoreThanTwoHoursApart_Succeeds()
    {
        // Arrange: Existing flight ends at +51h, new flight departs at +54h (3h gap > 2h buffer)
        var seatMap = CreateSeatMapData(flightId: 202, hoursUntilDeparture: 54, durationHours: 3, flightNumber: "EK500");
        var clock = new FakeClock(FixedUtcNow);
        var paymentGateway = new FakePaymentGateway();
        var bookingRepo = new FakeBookingRepository();
        var existingDep = FixedUtcNow.UtcDateTime.AddHours(48);
        bookingRepo.ExistingTickets.Add(CreateSeededTicket(
            flightId: 100,
            flightNumber: "J2100",
            depUtc: existingDep,
            arrUtc: existingDep.AddHours(3),
            passport: "AZE123456"));

        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds = [new SeatHold { Id = 1, FlightId = 202, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }]
        };
        var uow = new FakeUnitOfWork(new FakeFlightRepository(seatMap), new FakeSeatRepository([]), holdRepo, bookingRepo);
        var handler = new CheckoutCommandHandler(uow, new PricingService(new PricingSettings(), clock), new PnrGenerator(), paymentGateway, clock);

        var command = CreateValidCommand(202, [104]);
        command.Passengers[0].PassportNumber = "AZE123456";

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(paymentGateway.LastRequest);
        Assert.True(uow.TransactionCommitted);
    }

    [Fact]
    public async Task Handle_CancelledOldTicketOnSameFlight_Succeeds()
    {
        // Arrange: Existing booking is Cancelled on the same flight
        var seatMap = CreateSeatMapData(flightId: 100, hoursUntilDeparture: 48, durationHours: 3, flightNumber: "J2100");
        var clock = new FakeClock(FixedUtcNow);
        var paymentGateway = new FakePaymentGateway();
        var bookingRepo = new FakeBookingRepository();
        bookingRepo.ExistingTickets.Add(CreateSeededTicket(
            flightId: 100,
            flightNumber: "J2100",
            depUtc: seatMap.DepartureTimeUtc,
            arrUtc: seatMap.ArrivalTimeUtc!.Value,
            passport: "AZE123456",
            bookingStatus: BookingStatus.Cancelled,
            isCancelled: true));

        var holdRepo = new FakeSeatHoldRepository
        {
            ActiveHolds = [new SeatHold { Id = 1, FlightId = 100, SeatId = 104, UserId = TestUserId, ExpiresAtUtc = FixedUtcNow.UtcDateTime.AddMinutes(5) }]
        };
        var uow = new FakeUnitOfWork(new FakeFlightRepository(seatMap), new FakeSeatRepository([]), holdRepo, bookingRepo);
        var handler = new CheckoutCommandHandler(uow, new PricingService(new PricingSettings(), clock), new PnrGenerator(), paymentGateway, clock);

        var command = CreateValidCommand(100, [104]);
        command.Passengers[0].PassportNumber = "AZE123456";

        // Act
        var response = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(paymentGateway.LastRequest);
        Assert.True(uow.TransactionCommitted);
    }
}
