using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Bookings.Queries.GetBookingById;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Bookings;

public class GetBookingByIdQueryHandlerTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private static Booking CreateSampleBooking(int id = 42, string pnr = "AZ78KD")
    {
        var flight = new Flight
        {
            Id = 10,
            FlightNumber = "J2-100",
            DepartureTimeUtc = DateTime.UtcNow.AddDays(2),
            ArrivalTimeUtc = DateTime.UtcNow.AddDays(2).AddHours(3),
            Status = FlightStatus.Scheduled,
            Airline = new Airline { Name = "AZAL" },
            DepartureAirport = new Airport { IataCode = "GYD", Name = "Heydar Aliyev Int.", City = "Baku" },
            ArrivalAirport = new Airport { IataCode = "IST", Name = "Istanbul Airport", City = "Istanbul" }
        };

        var passenger = new Passenger
        {
            Id = 1,
            FirstName = "Ali",
            LastName = "Aliyev",
            PassportNumber = "C12345678",
            DateOfBirth = new DateTime(1995, 5, 20)
        };

        var seat = new Seat
        {
            Id = 101,
            SeatNumber = "12A",
            SeatClass = SeatClass.Economy
        };

        var ticket = new Ticket
        {
            Id = 1,
            TicketNumber = $"ET-{pnr}-12A",
            Flight = flight,
            FlightId = flight.Id,
            Passenger = passenger,
            PassengerId = passenger.Id,
            Seat = seat,
            SeatId = seat.Id,
            Price = 120.00m,
            IsCancelled = false
        };

        var payment = new Payment
        {
            Id = 1,
            Amount = 120.00m,
            PaymentDate = DateTime.UtcNow.AddHours(-1),
            PaymentMethod = "CreditCard",
            TransactionReference = "TXN-998877",
            Status = PaymentStatus.Success
        };

        return new Booking
        {
            Id = id,
            PnrCode = pnr,
            UserId = OwnerUserId,
            TotalAmount = 120.00m,
            Status = BookingStatus.Confirmed,
            ContactEmail = "ali@example.com",
            ContactPhone = "+994501234567",
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            Tickets = [ticket],
            Payment = payment
        };
    }

    private sealed class FakeBookingRepository(Booking? bookingToReturn) : IBookingRepository
    {
        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(bookingToReturn?.Id == id ? bookingToReturn : null);
        }

        public Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> FindAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Booking?> FirstOrDefaultAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Booking, bool>>? predicate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Booking> AddAsync(Booking entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Booking> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateAsync(Booking entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteAsync(Booking entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Booking entity) { }
        public void Delete(Booking entity) { }
        public void DeleteRange(IEnumerable<Booking> entities) { }
    }

    private sealed class FakeUnitOfWork(IBookingRepository bookingRepo) : IUnitOfWork
    {
        public IBookingRepository Bookings { get; } = bookingRepo;
        public IFlightRepository Flights => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAircraftRepository Aircrafts => throw new NotImplementedException();
        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Handle_AdminCanViewAnyBooking_ReturnsBookingDetails()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD");
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var handler = new GetBookingByIdQueryHandler(uow);

        var query = new GetBookingByIdQuery(BookingId: 42, UserId: OtherUserId, IsAdmin: true);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(42, result.Data.Id);
        Assert.Equal("AZ78KD", result.Data.PnrCode);
        Assert.Equal("J2-100", result.Data.FlightNumber);
        Assert.Single(result.Data.Tickets);
        Assert.Equal("12A", result.Data.Tickets[0].SeatNumber);
        Assert.Equal("Ali", result.Data.Tickets[0].PassengerFirstName);
        Assert.NotNull(result.Data.Payment);
        Assert.Equal("Success", result.Data.Payment.Status);
    }

    [Fact]
    public async Task Handle_OwnerCanViewOwnBooking_ReturnsBookingDetails()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD");
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var handler = new GetBookingByIdQueryHandler(uow);

        var query = new GetBookingByIdQuery(BookingId: 42, UserId: OwnerUserId, IsAdmin: false);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(42, result.Data!.Id);
    }

    [Fact]
    public async Task Handle_NonOwnerNonAdmin_ThrowsNotFound_SoTheBookingIdIsNotRevealed()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD");
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var handler = new GetBookingByIdQueryHandler(uow);

        var query = new GetBookingByIdQuery(BookingId: 42, UserId: OtherUserId, IsAdmin: false);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_BookingNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var uow = new FakeUnitOfWork(new FakeBookingRepository(null));
        var handler = new GetBookingByIdQueryHandler(uow);

        var query = new GetBookingByIdQuery(BookingId: 999, UserId: OwnerUserId, IsAdmin: true);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public void Validator_Fails_When_BookingId_Zero_Or_Negative()
    {
        var validator = new GetBookingByIdQueryValidator();
        var result = validator.Validate(new GetBookingByIdQuery(0, OwnerUserId));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetBookingByIdQuery.BookingId));
    }
}
