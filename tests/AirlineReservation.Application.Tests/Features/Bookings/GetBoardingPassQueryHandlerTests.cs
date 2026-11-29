using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Bookings.Queries.GetBoardingPass;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Bookings;

public class GetBoardingPassQueryHandlerTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private static Booking CreateSampleBooking(int id = 42, string pnr = "AZ78KD", BookingStatus status = BookingStatus.Confirmed)
    {
        var flight = new Flight
        {
            Id = 10,
            FlightNumber = "J2-100",
            DepartureTimeUtc = DateTime.UtcNow.AddDays(2),
            ArrivalTimeUtc = DateTime.UtcNow.AddDays(2).AddHours(3),
            Status = FlightStatus.Scheduled,
            Airline = new Airline { Name = "AZAL", Code = "J2" },
            Aircraft = new Aircraft { Model = "Airbus A320-200" },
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

        return new Booking
        {
            Id = id,
            PnrCode = pnr,
            UserId = OwnerUserId,
            Status = status,
            TotalAmount = 120.00m,
            ContactEmail = "ali@example.com",
            ContactPhone = "+994501234567",
            Tickets = [ticket]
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

    private class FakeBoardingPassGenerator : IBoardingPassGenerator
    {
        public BoardingPassModel? LastModel { get; private set; }
        public byte[] GeneratedBytes { get; set; } = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37]; // %PDF-1.7

        public Task<byte[]> GenerateBoardingPassPdfAsync(BoardingPassModel model, CancellationToken cancellationToken = default)
        {
            LastModel = model;
            return Task.FromResult(GeneratedBytes);
        }
    }

    [Fact]
    public async Task Handle_Returns_BoardingPass_When_Owner_Requests_Confirmed_Booking()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD", BookingStatus.Confirmed);
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        var query = new GetBoardingPassQuery(42, null, OwnerUserId, IsAdmin: false);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("BoardingPass_AZ78KD_12A.pdf", result.Data.FileName);
        Assert.Equal("application/pdf", result.Data.ContentType);
        Assert.NotEmpty(result.Data.FileBytes);

        Assert.NotNull(pdfGen.LastModel);
        Assert.Equal("AZ78KD", pdfGen.LastModel.PnrCode);
        Assert.Equal("Ali Aliyev", pdfGen.LastModel.PassengerName);
        Assert.Equal("12A", pdfGen.LastModel.SeatNumber);
        Assert.Equal("J2-100", pdfGen.LastModel.FlightNumber);
        Assert.Equal("GYD", pdfGen.LastModel.DepartureAirportCode);
        Assert.Equal("IST", pdfGen.LastModel.ArrivalAirportCode);
    }

    [Fact]
    public async Task Handle_Returns_BoardingPass_When_Admin_Requests_Any_Confirmed_Booking()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD", BookingStatus.Confirmed);
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        // Requesting as Admin with different user ID
        var query = new GetBoardingPassQuery(42, null, OtherUserId, IsAdmin: true);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("BoardingPass_AZ78KD_12A.pdf", result.Data.FileName);
    }

    [Fact]
    public async Task Handle_Throws_NotFoundException_When_Booking_Not_Found()
    {
        // Arrange
        var uow = new FakeUnitOfWork(new FakeBookingRepository(null));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        var query = new GetBoardingPassQuery(999, null, OwnerUserId, IsAdmin: false);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_ForbiddenException_When_User_Is_Not_Owner_And_Not_Admin()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD", BookingStatus.Confirmed);
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        var query = new GetBoardingPassQuery(42, null, OtherUserId, IsAdmin: false);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(query, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_BadRequestException_When_Booking_Is_Not_Confirmed()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD", BookingStatus.Cancelled);
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        var query = new GetBoardingPassQuery(42, null, OwnerUserId, IsAdmin: false);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<BadRequestException>(() => handler.Handle(query, CancellationToken.None));
        Assert.NotNull(ex);
        Assert.Contains("Confirmed", ex.Message);
    }

    [Fact]
    public async Task Handle_Throws_NotFoundException_When_Specific_Ticket_Not_Found()
    {
        // Arrange
        var booking = CreateSampleBooking(42, "AZ78KD", BookingStatus.Confirmed);
        var uow = new FakeUnitOfWork(new FakeBookingRepository(booking));
        var pdfGen = new FakeBoardingPassGenerator();
        var handler = new GetBoardingPassQueryHandler(uow, pdfGen);

        // Asking for TicketId 999 which does not exist
        var query = new GetBoardingPassQuery(42, 999, OwnerUserId, IsAdmin: false);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(query, CancellationToken.None));
    }
}
