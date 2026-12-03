using System.Linq.Expressions;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Flight;
using AirlineReservation.Application.Features.Flights.Queries.GetRouteStartingPrices;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Flights;

public class GetRouteStartingPricesQueryHandlerTests
{
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTime NowUtc = FixedNowUtc.UtcDateTime;

    private static readonly Airport Gyd = new() { Id = 1, IataCode = "GYD", City = "Baku", Name = "Heydar Aliyev" };
    private static readonly Airport Ist = new() { Id = 2, IataCode = "IST", City = "Istanbul", Name = "Istanbul Airport" };
    private static readonly Airport Dxb = new() { Id = 4, IataCode = "DXB", City = "Dubai", Name = "Dubai Intl" };
    private static readonly Airport Lhr = new() { Id = 6, IataCode = "LHR", City = "London", Name = "Heathrow" };

    private readonly FakeClock _clock = new(FixedNowUtc);
    private readonly FakeFlightRepository _flights = new();
    private readonly GetRouteStartingPricesQueryHandler _sut;

    public GetRouteStartingPricesQueryHandlerTests()
    {
        var uow = new FakeUnitOfWork(_flights, new FakeAirportRepository(Gyd, Ist, Dxb, Lhr));
        var finder = new CheapestFlightFinder(uow, new PricingService(new PricingSettings(), _clock));
        var businessTime = new BusinessTimeService(_clock, TimeZoneHelper.ResolveTimeZone("Asia/Baku"));
        _sut = new GetRouteStartingPricesQueryHandler(uow, finder, businessTime, _clock);
    }

    [Fact]
    public async Task Handle_ReturnsCheapestUpcomingFlightWithItsRealDurationAndStops()
    {
        _flights.Seed(
            CreateFlight(1, Gyd, Ist, NowUtc.AddDays(10), basePrice: 200m, duration: TimeSpan.FromMinutes(175)),
            CreateFlight(2, Gyd, Ist, NowUtc.AddDays(12), basePrice: 150m, duration: TimeSpan.FromMinutes(170)),
            CreateFlight(3, Gyd, Lhr, NowUtc.AddDays(8), basePrice: 280m, duration: TimeSpan.FromMinutes(460), stops: 1));

        var result = await _sut.Handle(new GetRouteStartingPricesQuery("GYD", "IST,LHR"), CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.Count);

        var ist = Assert.Single(result.Data, r => r.ArrivalAirportIata == "IST");
        Assert.Equal("GYD", ist.DepartureAirportIata);
        Assert.Equal(2, ist.FlightId);
        Assert.Equal(150m, ist.StartingPrice);
        Assert.Equal(170, ist.DurationMinutes);
        Assert.Equal(0, ist.Stops);

        var lhr = Assert.Single(result.Data, r => r.ArrivalAirportIata == "LHR");
        Assert.Equal(280m, lhr.StartingPrice);
        Assert.Equal(460, lhr.DurationMinutes);
        Assert.Equal(1, lhr.Stops);
    }

    [Fact]
    public async Task Handle_ReturnsDepartureDateInBakuLocalDay()
    {
        // 21:00Z is 01:00 the next day in Baku (UTC+4): the flight search lists it on that local day
        var departureUtc = new DateTime(2026, 11, 15, 21, 0, 0, DateTimeKind.Utc);
        _flights.Seed(CreateFlight(1, Gyd, Ist, departureUtc, basePrice: 160m));

        var result = await _sut.Handle(new GetRouteStartingPricesQuery("GYD", "IST"), CancellationToken.None);

        var ist = Assert.Single(result.Data!);
        Assert.Equal(new DateOnly(2026, 11, 16), ist.DepartureDateLocal);
    }

    [Fact]
    public async Task Handle_UsesPricingServiceStartingPrice_NotBasePrice()
    {
        // Lower BasePrice, but inside the last-minute window: 100 x 1.2 = 120 > 110
        _flights.Seed(
            CreateFlight(1, Gyd, Dxb, NowUtc.AddDays(1), basePrice: 100m),
            CreateFlight(2, Gyd, Dxb, NowUtc.AddDays(10), basePrice: 110m));

        var result = await _sut.Handle(new GetRouteStartingPricesQuery("GYD", "DXB"), CancellationToken.None);

        var dxb = Assert.Single(result.Data!);
        Assert.Equal(2, dxb.FlightId);
        Assert.Equal(110m, dxb.StartingPrice);
    }

    [Fact]
    public async Task Handle_LeavesOutRoutesWithoutUpcomingFlightsAndUnknownCodes()
    {
        _flights.Seed(
            CreateFlight(1, Gyd, Ist, NowUtc.AddDays(5), basePrice: 160m),
            CreateFlight(2, Gyd, Dxb, NowUtc.AddDays(-1), basePrice: 90m),
            CreateFlight(3, Gyd, Dxb, NowUtc.AddDays(CheapestFlightFinder.UpcomingSearchWindowDays + 1), basePrice: 90m),
            CreateFlight(4, Gyd, Lhr, NowUtc.AddDays(5), basePrice: 90m, status: FlightStatus.Cancelled));

        var result = await _sut.Handle(new GetRouteStartingPricesQuery("gyd", "ist,DXB,LHR,XXX"), CancellationToken.None);

        Assert.True(result.Success);
        var only = Assert.Single(result.Data!);
        Assert.Equal("IST", only.ArrivalAirportIata);
    }

    [Fact]
    public async Task Handle_UnknownDepartureAirport_ReturnsEmptyList()
    {
        _flights.Seed(CreateFlight(1, Gyd, Ist, NowUtc.AddDays(5), basePrice: 160m));

        var result = await _sut.Handle(new GetRouteStartingPricesQuery("XXX", "IST"), CancellationToken.None);

        Assert.True(result.Success);
        Assert.Empty(result.Data!);
    }

    [Theory]
    [InlineData("GYD", "IST,DXB", true)]
    [InlineData("gyd", " ist , dxb ", true)]
    [InlineData("", "IST", false)]
    [InlineData("GY", "IST", false)]
    [InlineData("GYD", "", false)]
    [InlineData("GYD", "IST,DUBAI", false)]
    [InlineData("GYD", "AAA,BBB,CCC,DDD,EEE,FFF,GGG,HHH,III,JJJ,KKK", false)]
    public void Validator_ChecksAirportCodes(string from, string to, bool expectedValid)
    {
        var validator = new GetRouteStartingPricesQueryValidator();

        var result = validator.Validate(new GetRouteStartingPricesQuery(from, to));

        Assert.Equal(expectedValid, result.IsValid);
    }

    private static Flight CreateFlight(
        int id,
        Airport dep,
        Airport arr,
        DateTime departureTimeUtc,
        decimal basePrice,
        TimeSpan? duration = null,
        int stops = 0,
        FlightStatus status = FlightStatus.Scheduled) =>
        new()
        {
            Id = id,
            FlightNumber = $"J2-{id:000}",
            DepartureAirportId = dep.Id,
            DepartureAirport = dep,
            ArrivalAirportId = arr.Id,
            ArrivalAirport = arr,
            DepartureTimeUtc = departureTimeUtc,
            ArrivalTimeUtc = departureTimeUtc + (duration ?? TimeSpan.FromHours(3)),
            Stops = stops,
            BasePrice = basePrice,
            Status = status,
            Aircraft = new Aircraft { Id = id, Model = "A320", TailNumber = $"4K-{id}", TotalSeats = 150 },
            Airline = new Airline { Id = 1, Code = "J2", Name = "AZAL" }
        };

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeUnitOfWork(IFlightRepository flights, IAirportRepository airports) : IUnitOfWork
    {
        public IFlightRepository Flights => flights;
        public IAirportRepository Airports => airports;
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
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

    private sealed class FakeAirportRepository(params Airport[] airports) : IAirportRepository
    {
        public Task<IReadOnlyList<Airport>> FindAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Airport>>(airports.Where(predicate.Compile()).ToList());

        public Task<IReadOnlyList<Airport>> SearchAsync(string? searchTerm, int limit = 10, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Airport>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Airport?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Airport?> FirstOrDefaultAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Airport, bool>>? predicate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Airport> AddAsync(Airport entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Airport> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Airport entity) => throw new NotImplementedException();
        public void Delete(Airport entity) => throw new NotImplementedException();
        public void DeleteRange(IEnumerable<Airport> entities) => throw new NotImplementedException();
    }

    /// <summary>Same filter and order as FlightRepository.GetUpcomingFlightsByBasePriceAsync.</summary>
    private sealed class FakeFlightRepository : IFlightRepository
    {
        private readonly List<Flight> _flights = [];

        public void Seed(params Flight[] flights) => _flights.AddRange(flights);

        public Task<IReadOnlyList<Flight>> GetUpcomingFlightsByBasePriceAsync(
            DateTime nowUtc,
            DateTime untilUtc,
            int skip,
            int take,
            IReadOnlyCollection<int>? departureAirportIds = null,
            IReadOnlyCollection<int>? arrivalAirportIds = null,
            CancellationToken cancellationToken = default)
        {
            var page = _flights
                .Where(f => !f.IsDeleted
                            && f.Status == FlightStatus.Scheduled
                            && f.DepartureTimeUtc > nowUtc
                            && f.DepartureTimeUtc <= untilUtc)
                .Where(f => departureAirportIds is not { Count: > 0 } || departureAirportIds.Contains(f.DepartureAirportId))
                .Where(f => arrivalAirportIds is not { Count: > 0 } || arrivalAirportIds.Contains(f.ArrivalAirportId))
                .OrderBy(f => f.BasePrice)
                .ThenBy(f => f.DepartureTimeUtc)
                .ThenBy(f => f.Id)
                .Skip(skip)
                .Take(take)
                .ToList();

            return Task.FromResult<IReadOnlyList<Flight>>(page);
        }

        public Task<IReadOnlyList<FlightDto>> SearchFlightsAsync(int departureAirportId, int arrivalAirportId, DateTime startUtc, DateTime endUtc, DateTime nowUtc, int passengersCount = 1, int? airlineId = null, int? maxStops = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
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
