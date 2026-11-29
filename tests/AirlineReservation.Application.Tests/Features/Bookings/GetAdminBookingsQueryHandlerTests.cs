using System.Linq.Expressions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.Features.Bookings.Queries.GetAdminBookings;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Bookings;

public class GetAdminBookingsQueryHandlerTests
{
    private static readonly DateTime FixedUtcNow = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TestUserId = Guid.NewGuid();

    private static Booking CreateBooking(int id, string pnr, string lastName, decimal amount, BookingStatus status)
    {
        var departureAirport = new Airport { IataCode = "GYD", Name = "Heydar Aliyev", City = "Baku" };
        var arrivalAirport = new Airport { IataCode = "IST", Name = "Istanbul Airport", City = "Istanbul" };
        var airline = new Airline { Name = "Azerbaijan Airlines", Code = "J2" };

        var flight = new Flight
        {
            Id = 100 + id,
            FlightNumber = $"J2-{id:D3}",
            DepartureAirport = departureAirport,
            ArrivalAirport = arrivalAirport,
            Airline = airline,
            DepartureTimeUtc = FixedUtcNow.AddDays(2),
            ArrivalTimeUtc = FixedUtcNow.AddDays(2).AddHours(3),
            Status = FlightStatus.Scheduled
        };

        var ticket = new Ticket
        {
            Id = id,
            TicketNumber = $"ET-{pnr}-1",
            Flight = flight,
            FlightId = flight.Id,
            Seat = new Seat { SeatNumber = "12A", SeatClass = SeatClass.Economy },
            Passenger = new Passenger { FirstName = "Ali", LastName = lastName },
            Price = amount,
            IsCancelled = status == BookingStatus.Cancelled
        };

        return new Booking
        {
            Id = id,
            PnrCode = pnr,
            UserId = TestUserId,
            ContactEmail = $"{lastName.ToLower()}@example.com",
            ContactPhone = "+994501234567",
            TotalAmount = amount,
            Status = status,
            CreatedAt = FixedUtcNow.AddDays(-1),
            Tickets = [ticket],
            Payment = new Payment
            {
                Id = id,
                Amount = amount,
                PaymentDate = FixedUtcNow.AddDays(-1),
                PaymentMethod = "CreditCard",
                TransactionReference = $"TXN-{id:D6}",
                Status = PaymentStatus.Success
            }
        };
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public string? CapturedSearch { get; private set; }
        public string? CapturedStatus { get; private set; }
        public DateTime? CapturedFromDate { get; private set; }
        public DateTime? CapturedToDate { get; private set; }
        public int CapturedPageNumber { get; private set; }
        public int CapturedPageSize { get; private set; }

        public List<Booking> BookingsToReturn { get; set; } = [];

        public Task<PagedResult<Booking>> GetAdminBookingsAsync(
            string? search,
            string? status,
            DateTime? fromDate,
            DateTime? toDate,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            CapturedSearch = search;
            CapturedStatus = status;
            CapturedFromDate = fromDate;
            CapturedToDate = toDate;
            CapturedPageNumber = pageNumber;
            CapturedPageSize = pageSize;

            return Task.FromResult(new PagedResult<Booking>(
                BookingsToReturn,
                BookingsToReturn.Count,
                pageNumber,
                pageSize));
        }

        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default) => throw new NotImplementedException();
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
    public async Task Handle_Returns_Paged_AdminBookings_Successfully()
    {
        // Arrange
        var fakeRepo = new FakeBookingRepository
        {
            BookingsToReturn =
            [
                CreateBooking(1, "AZ78KD", "Aliyev", 150m, BookingStatus.Confirmed),
                CreateBooking(2, "BK99ZZ", "Mammadov", 220m, BookingStatus.Cancelled)
            ]
        };
        var uow = new FakeUnitOfWork(fakeRepo);
        var handler = new GetAdminBookingsQueryHandler(uow);

        var query = new GetAdminBookingsQuery(
            Search: "AZ",
            Status: "Confirmed",
            FromDate: FixedUtcNow.AddDays(-3),
            ToDate: FixedUtcNow,
            PageNumber: 1,
            PageSize: 10);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.TotalCount);
        Assert.Equal(2, result.Data.Items.Count);

        var first = result.Data.Items[0];
        Assert.Equal("AZ78KD", first.PnrCode);
        Assert.Equal("aliyev@example.com", first.ContactEmail);
        Assert.Equal("Confirmed", first.Status);
        Assert.Equal("J2-001", first.FlightNumber);
        Assert.Equal("GYD", first.DepartureAirportCode);
        Assert.Equal("IST", first.ArrivalAirportCode);
        Assert.Equal("Ali Aliyev", first.PassengerNames);
        Assert.Equal("Success", first.PaymentStatus);

        // Verify repository captured parameters
        Assert.Equal("AZ", fakeRepo.CapturedSearch);
        Assert.Equal("Confirmed", fakeRepo.CapturedStatus);
        Assert.Equal(1, fakeRepo.CapturedPageNumber);
        Assert.Equal(10, fakeRepo.CapturedPageSize);
    }

    [Fact]
    public void Validator_Fails_When_PageNumber_Less_Than_1()
    {
        var validator = new GetAdminBookingsQueryValidator();
        var query = new GetAdminBookingsQuery(PageNumber: 0);

        var result = validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(GetAdminBookingsQuery.PageNumber));
    }

    [Fact]
    public void Validator_Fails_When_FromDate_Greater_Than_ToDate()
    {
        var validator = new GetAdminBookingsQueryValidator();
        var query = new GetAdminBookingsQuery(
            FromDate: DateTime.UtcNow.AddDays(1),
            ToDate: DateTime.UtcNow);

        var result = validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Başlanğıc tarixi"));
    }

    [Fact]
    public void Validator_Succeeds_With_Valid_Parameters()
    {
        var validator = new GetAdminBookingsQueryValidator();
        var query = new GetAdminBookingsQuery(
            Search: "test",
            Status: "Confirmed",
            FromDate: DateTime.UtcNow.AddDays(-7),
            ToDate: DateTime.UtcNow,
            PageNumber: 1,
            PageSize: 20);

        var result = validator.Validate(query);

        Assert.True(result.IsValid);
    }
}
