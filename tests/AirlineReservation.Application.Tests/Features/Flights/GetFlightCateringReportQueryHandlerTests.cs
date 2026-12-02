using System.Linq.Expressions;
using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Queries.GetFlightCateringReport;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Specifications;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class GetFlightCateringReportQueryHandlerTests
{
    [Fact]
    public async Task Handle_FlightWithMixedMealsAndBaggage_GroupsInFixedOrderAndComputesCheckoutAlignedRevenue()
    {
        var repo = new FakeFlightRepository();
        repo.SeedFlight(10, "J2-101");
        repo.SeedTickets(
            CreateTicket(10, "Standard", "Standard"),
            CreateTicket(10, "Standard", "Heavy20"),
            CreateTicket(10, "Breakfast", "Standard"),
            CreateTicket(10, "Breakfast", "Heavy32"),
            CreateTicket(10, "Vegetarian", "Heavy20"),
            CreateTicket(10, "Halal", "Standard"));

        var handler = new GetFlightCateringReportQueryHandler(new FakeUnitOfWork(repo));

        var result = await handler.Handle(new GetFlightCateringReportQuery(10), CancellationToken.None);

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(10, result.Data.FlightId);
        Assert.Equal("J2-101", result.Data.FlightNumber);
        Assert.Equal(6, result.Data.TotalActivePassengers);

        // Fixed meal order: Standard, Breakfast, Vegetarian, Halal
        Assert.Equal(["Standard", "Breakfast", "Vegetarian", "Halal"], result.Data.Meals.Select(m => m.MealOption).ToArray());
        Assert.Equal(2, result.Data.Meals[0].Count);
        Assert.Equal(2, result.Data.Meals[1].Count);
        Assert.Equal(1, result.Data.Meals[2].Count);
        Assert.Equal(1, result.Data.Meals[3].Count);

        decimal expectedRevenue =
            (2 * AncillaryPricing.GetMealFee(AncillaryPricing.StandardOption)) +
            (2 * AncillaryPricing.GetMealFee(AncillaryPricing.BreakfastMealOption)) +
            (1 * AncillaryPricing.GetMealFee(AncillaryPricing.VegetarianMealOption)) +
            (1 * AncillaryPricing.GetMealFee(AncillaryPricing.HalalMealOption));

        Assert.Equal(63.00m, expectedRevenue);
        Assert.Equal(expectedRevenue, result.Data.ExtraMealRevenue);

        // Baggage summary counts
        Assert.Equal(["Standard", "Heavy20", "Heavy32"], result.Data.Baggage.Select(b => b.BaggageOption).ToArray());
        Assert.Equal(3, result.Data.Baggage[0].Count);
        Assert.Equal(2, result.Data.Baggage[1].Count);
        Assert.Equal(1, result.Data.Baggage[2].Count);
    }

    [Fact]
    public async Task Handle_ExcludesCancelledTicketsAndCancelledBookings()
    {
        var repo = new FakeFlightRepository();
        repo.SeedFlight(20, "J2-202");
        repo.SeedTickets(
            CreateTicket(20, "Breakfast", "Heavy20", isCancelled: false, bookingStatus: BookingStatus.Confirmed),
            CreateTicket(20, "Vegetarian", "Heavy32", isCancelled: true, bookingStatus: BookingStatus.Confirmed),
            CreateTicket(20, "Halal", "Heavy20", isCancelled: false, bookingStatus: BookingStatus.Cancelled),
            CreateTicket(20, "Breakfast", "Standard", isCancelled: false, bookingStatus: BookingStatus.Expired));

        var handler = new GetFlightCateringReportQueryHandler(new FakeUnitOfWork(repo));

        var result = await handler.Handle(new GetFlightCateringReportQuery(20), CancellationToken.None);

        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data.TotalActivePassengers);
        Assert.Equal(15.00m, result.Data.ExtraMealRevenue);
        Assert.Equal(0, result.Data.Meals.First(m => m.MealOption == "Standard").Count);
        Assert.Equal(1, result.Data.Meals.First(m => m.MealOption == "Breakfast").Count);
        Assert.Equal(0, result.Data.Meals.First(m => m.MealOption == "Vegetarian").Count);
        Assert.Equal(0, result.Data.Meals.First(m => m.MealOption == "Halal").Count);
    }

    [Fact]
    public async Task Handle_FlightWithNoTickets_ReturnsZeroCountsAndZeroRevenue()
    {
        var repo = new FakeFlightRepository();
        repo.SeedFlight(30, "J2-303");

        var handler = new GetFlightCateringReportQueryHandler(new FakeUnitOfWork(repo));

        var result = await handler.Handle(new GetFlightCateringReportQuery(30), CancellationToken.None);

        Assert.NotNull(result.Data);
        Assert.Equal(0, result.Data.TotalActivePassengers);
        Assert.Equal(0m, result.Data.ExtraMealRevenue);
        Assert.Equal(4, result.Data.Meals.Count);
        Assert.All(result.Data.Meals, m => Assert.Equal(0, m.Count));
        Assert.Equal(3, result.Data.Baggage.Count);
        Assert.All(result.Data.Baggage, b => Assert.Equal(0, b.Count));
    }

    [Fact]
    public async Task Handle_FlightNotFound_ThrowsNotFoundException()
    {
        var repo = new FakeFlightRepository();
        var handler = new GetFlightCateringReportQueryHandler(new FakeUnitOfWork(repo));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetFlightCateringReportQuery(999), CancellationToken.None));
    }

    private static Ticket CreateTicket(
        int flightId,
        string mealOption,
        string baggageOption,
        bool isCancelled = false,
        BookingStatus bookingStatus = BookingStatus.Confirmed) =>
        new()
        {
            FlightId = flightId,
            MealOption = mealOption,
            BaggageOption = baggageOption,
            IsCancelled = isCancelled,
            IsDeleted = false,
            Booking = new Booking
            {
                Status = bookingStatus,
                IsDeleted = false
            }
        };

    private sealed class FakeUnitOfWork(IFlightRepository flights) : IUnitOfWork
    {
        public IFlightRepository Flights => flights;
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();
        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeFlightRepository : IFlightRepository
    {
        private readonly Dictionary<int, string> _flights = [];
        private readonly List<Ticket> _tickets = [];

        public void SeedFlight(int id, string flightNumber) => _flights[id] = flightNumber;
        public void SeedTickets(params Ticket[] tickets) => _tickets.AddRange(tickets);

        public Task<FlightCateringSummaryData?> GetFlightCateringSummaryAsync(
            int flightId,
            CancellationToken cancellationToken = default)
        {
            if (!_flights.TryGetValue(flightId, out var flightNumber))
            {
                return Task.FromResult<FlightCateringSummaryData?>(null);
            }

            var active = _tickets
                .Where(t => t.FlightId == flightId && TicketSpecifications.IsActiveCompiled(t))
                .ToList();

            var mealCounts = active
                .GroupBy(t => t.MealOption)
                .Select(g => new FlightOptionCount(g.Key, g.Count()))
                .ToList();

            var baggageCounts = active
                .GroupBy(t => t.BaggageOption)
                .Select(g => new FlightOptionCount(g.Key, g.Count()))
                .ToList();

            return Task.FromResult<FlightCateringSummaryData?>(
                new FlightCateringSummaryData(flightId, flightNumber, mealCounts, baggageCounts));
        }

        public Task<(IReadOnlyList<FlightDto> Items, int TotalCount)> SearchFlightsAsync(
            int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc,
            int passengersCount = 1, decimal? minPrice = null, decimal? maxPrice = null, int? airlineId = null,
            int? maxStops = null, string? sortBy = null, string? sortDirection = null, int page = 1, int pageSize = 10,
            CancellationToken cancellationToken = default) => throw new NotImplementedException();

        public Task<Flight?> GetFlightWithDetailsAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FlightSeatMapData?> GetFlightSeatMapDataAsync(int flightId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsAsync(int count = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Flight>> FindAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight?> FirstOrDefaultAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Flight, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Flight, bool>>? predicate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Flight> AddAsync(Flight entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Flight> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Flight entity) => throw new NotImplementedException();
        public void Delete(Flight entity) => throw new NotImplementedException();
        public void DeleteRange(IEnumerable<Flight> entities) => throw new NotImplementedException();
    }
}
