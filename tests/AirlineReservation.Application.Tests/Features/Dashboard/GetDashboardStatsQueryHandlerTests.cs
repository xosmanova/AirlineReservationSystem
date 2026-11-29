using System.Linq.Expressions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Dashboard;
using AirlineReservation.Application.Features.Dashboard.Queries.GetDashboardStats;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Dashboard;

public class GetDashboardStatsQueryHandlerTests
{
    private sealed class FakeBookingRepository : IBookingRepository
    {
        public DateTime? CapturedFromDate { get; private set; }
        public DateTime? CapturedToDate { get; private set; }
        public DashboardStatsDto StatsToReturn { get; set; } = new();

        public Task<DashboardStatsDto> GetDashboardStatsAsync(
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken cancellationToken = default)
        {
            CapturedFromDate = fromDate;
            CapturedToDate = toDate;
            return Task.FromResult(StatsToReturn);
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
    public async Task Handle_Returns_DashboardStats_With_Exact_Metrics()
    {
        // Arrange
        var expectedStats = new DashboardStatsDto
        {
            TodayFlightsCount = 4,
            TotalTicketsSold = 120,
            TotalRevenue = 24000m,
            OccupancyPercentage = 75.50m,
            CancellationRate = 5.25m,
            AverageTicketPrice = 200m,
            TotalBookingsCount = 100,
            CancelledBookingsCount = 5,
            TopRoutes =
            [
                new PopularRouteStatDto
                {
                    DepartureAirportIata = "GYD",
                    ArrivalAirportIata = "IST",
                    RouteName = "GYD ➔ IST",
                    TicketsSold = 80,
                    TotalRevenue = 16000m
                }
            ],
            DailyRevenues =
            [
                new DailyRevenueStatDto
                {
                    Date = "2026-11-28",
                    Revenue = 12000m,
                    TicketCount = 60
                }
            ],
            FlightOccupancies =
            [
                new FlightOccupancyStatDto
                {
                    FlightId = 1,
                    FlightNumber = "J2-101",
                    Route = "GYD ➔ IST",
                    TotalSeats = 180,
                    BookedSeats = 150,
                    OccupancyPercentage = 83.3m,
                    Status = "Scheduled"
                }
            ]
        };

        var fakeRepo = new FakeBookingRepository { StatsToReturn = expectedStats };
        var uow = new FakeUnitOfWork(fakeRepo);
        var handler = new GetDashboardStatsQueryHandler(uow);

        var fromDate = new DateTime(2026, 11, 1);
        var toDate = new DateTime(2026, 11, 28);
        var query = new GetDashboardStatsQuery(fromDate, toDate);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(4, result.Data.TodayFlightsCount);
        Assert.Equal(120, result.Data.TotalTicketsSold);
        Assert.Equal(24000m, result.Data.TotalRevenue);
        Assert.Equal(75.50m, result.Data.OccupancyPercentage);
        Assert.Equal(5.25m, result.Data.CancellationRate);
        Assert.Equal(200m, result.Data.AverageTicketPrice);
        Assert.Single(result.Data.TopRoutes);
        Assert.Equal("GYD ➔ IST", result.Data.TopRoutes[0].RouteName);
        Assert.Single(result.Data.DailyRevenues);
        Assert.Single(result.Data.FlightOccupancies);

        Assert.Equal(fromDate, fakeRepo.CapturedFromDate);
        Assert.Equal(toDate, fakeRepo.CapturedToDate);
    }

    [Fact]
    public void Validator_Fails_When_FromDate_Greater_Than_ToDate()
    {
        var validator = new GetDashboardStatsQueryValidator();
        var query = new GetDashboardStatsQuery(
            FromDate: DateTime.UtcNow.AddDays(1),
            ToDate: DateTime.UtcNow);

        var result = validator.Validate(query);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Başlanğıc tarixi"));
    }

    [Fact]
    public void Validator_Succeeds_When_Dates_Are_Valid()
    {
        var validator = new GetDashboardStatsQueryValidator();
        var query = new GetDashboardStatsQuery(
            FromDate: DateTime.UtcNow.AddDays(-7),
            ToDate: DateTime.UtcNow);

        var result = validator.Validate(query);

        Assert.True(result.IsValid);
    }
}
