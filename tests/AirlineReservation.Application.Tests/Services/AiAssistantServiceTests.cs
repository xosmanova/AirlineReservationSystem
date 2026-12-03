using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Services;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using AirlineReservation.Domain.Specifications;
using System.Linq.Expressions;
using Xunit;

namespace AirlineReservation.Application.Tests.Services;

public class AiAssistantServiceTests
{
    private static readonly DateTimeOffset FixedNowUtc = new(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeClock _clock = new(FixedNowUtc);
    private readonly IBusinessTime _businessTime;
    private readonly FakeAirportRepository _airportRepository = new();
    private readonly FakeFlightRepository _flightRepository = new();
    private readonly AiAssistantService _sut;

    public AiAssistantServiceTests()
    {
        _businessTime = new BusinessTimeService(_clock, TimeZoneHelper.ResolveTimeZone("Asia/Baku"));
        var uow = new FakeUnitOfWork(_flightRepository, _airportRepository);
        _sut = new AiAssistantService(uow, _businessTime, _clock);
    }

    [Theory]
    [InlineData("baqaj çəkisi nə qədərdir?", "az", "Baggage")]
    [InlineData("Can I bring a luggage on board?", "en", "Baggage")]
    [InlineData("əl yükü neçə kq ola bilər?", "az", "Baggage")]
    public async Task ProcessQueryAsync_BaggageInquiry_ReturnsBaggageCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.NotEmpty(response.Answer);
        Assert.NotNull(response.ActionUrl);
        Assert.NotEmpty(response.SuggestedQuestions);
    }

    [Theory]
    [InlineData("bileti ləğv etmək istəyirəm, qaytarılma necədir?", "az", "Refund")]
    [InlineData("What is the refund penalty percentage?", "en", "Refund")]
    [InlineData("cərimə faizi nə qədərdir?", "az", "Refund")]
    [InlineData("bileti legv etmek olar?", "az", "Refund")]
    [InlineData("biletin pulu qaytarilir?", "az", "Refund")]
    public async Task ProcessQueryAsync_RefundInquiry_ReturnsRefundCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Contains(lang == "en" ? "refund" : "qaytarılma", response.Answer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("100%", response.Answer);
        Assert.Contains("80%", response.Answer);
        Assert.Contains("60%", response.Answer);
        Assert.Contains("50%", response.Answer);
        Assert.Contains("40%", response.Answer);
        Assert.Contains("20%", response.Answer);
        Assert.Contains(lang == "en" ? "After departure" : "Uçuş başladıqdan sonra", response.Answer, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("my-trips.html", response.ActionUrl);
    }

    [Fact]
    public async Task ProcessQueryAsync_LegvAndLegvWithDiacritics_MatchSameRefundTopic()
    {
        var withDiacritics = await _sut.ProcessQueryAsync("bileti ləğv et", "az");
        var asciiOnly = await _sut.ProcessQueryAsync("bileti legv et", "az");

        Assert.Equal("Refund", withDiacritics.Category);
        Assert.Equal(withDiacritics.Category, asciiOnly.Category);
        Assert.Equal(withDiacritics.Answer, asciiOnly.Answer);
    }

    [Theory]
    [InlineData("təyyarəni canlı izləmək olar?", "az", "Tracking")]
    [InlineData("Where is the live flight radar map?", "en", "Tracking")]
    [InlineData("uçuş hazırda hardadır?", "az", "Tracking")]
    [InlineData("teyyareni izlemek isteyirem", "az", "Tracking")]
    public async Task ProcessQueryAsync_TrackingInquiry_ReturnsTrackingCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Equal("tracking.html", response.ActionUrl);
    }

    [Theory]
    [InlineData("10 dəqiqəlik hold nədir?", "az", "Hold")]
    [InlineData("Explain the seat lock and hold guarantee", "en", "Hold")]
    [InlineData("10 deqiqe erzinde yer qorunur?", "az", "Hold")]
    public async Task ProcessQueryAsync_HoldInquiry_ReturnsHoldCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal(expectedCategory, response.Category);
        Assert.Contains("10", response.Answer);
    }

    [Theory]
    [InlineData("New Yorka ucus var?", "az", "Destinations")]
    [InlineData("PDF boarding pass nece yukleyim?", "az", "CheckIn")]
    public async Task ProcessQueryAsync_MultiWordAndStemKeywords_MatchExpectedCategory(string message, string lang, string expectedCategory)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.Equal(expectedCategory, response.Category);
    }

    [Theory]
    [InlineData("salam necəsən?", "az")]
    [InlineData("salam necəsən", "az")]
    [InlineData("hello, how can you help me?", "en")]
    [InlineData("random query that does not match keywords", "en")]
    public async Task ProcessQueryAsync_UnrecognizedOrGreeting_ReturnsHonestFallback(string message, string lang)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.NotNull(response);
        Assert.Equal("General", response.Category);
        Assert.Equal("flights.html", response.ActionUrl);
        Assert.NotEmpty(response.SuggestedQuestions);

        if (lang == "en")
        {
            Assert.Contains("did not fully understand", response.Answer, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("cheapest flights", response.Answer, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.StartsWith("Bu sualı tam anlamadım.", response.Answer);
            Assert.Contains("ən ucuz uçuşlar", response.Answer);
        }
    }

    [Theory]
    [InlineData("I am a passenger", "en")]
    [InlineData("What is the capital city?", "en")]
    [InlineData("Please deliver this message", "en")]
    public async Task ProcessQueryAsync_SubstringFalsePositives_FallBackToGeneral(string message, string lang)
    {
        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.Equal("General", response.Category);
        Assert.Contains("did not fully understand", response.Answer, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessQueryAsync_CheapestFlightAz_SelectsCheapestEligibleFlight()
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı,Baki");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");
        var dxb = CreateAirport(3, "DXB", "Dubai", "Dubai,Dubay");

        _flightRepository.SeedFlights(
            CreateFlight(1, "J2-200", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(5).AddHours(10), 220m, FlightStatus.Scheduled, totalSeats: 10),
            CreateFlight(2, "J2-055", gyd, dxb, new DateTime(2026, 11, 15, 6, 30, 0, DateTimeKind.Utc), 95m, FlightStatus.Scheduled, totalSeats: 10),
            CreateFlight(3, "J2-300", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(2), 140m, FlightStatus.Scheduled, totalSeats: 10));

        var response = await _sut.ProcessQueryAsync("ən ucuz uçuşun qiyməti nə qədərdi", "az");

        Assert.Equal("CheapestFlight", response.Category);
        Assert.Equal("flights.html", response.ActionUrl);
        Assert.Equal("Uçuşları Kəşf Et", response.ActionTitle);
        Assert.Equal(
            "Hazırda ən ucuz reys: Baku (GYD) → Dubai (DXB), 15.11.2026 10:30, reys J2-055 — 95.00 ₼-dan başlayaraq. Qiymət seçdiyiniz oturacağa görə dəyişə bilər.",
            response.Answer);
    }

    [Fact]
    public async Task ProcessQueryAsync_CheapestFlight_ExcludesCancelledPastBeyond30DaysAndFullFlights()
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");

        // 1. Cancelled cheap flight (must be ignored)
        var cancelled = CreateFlight(1, "J2-101", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(3), 50m, FlightStatus.Cancelled, totalSeats: 10);
        // 2. Past flight (must be ignored)
        var past = CreateFlight(2, "J2-102", gyd, ist, FixedNowUtc.UtcDateTime.AddHours(-1), 60m, FlightStatus.Scheduled, totalSeats: 10);
        // 3. Beyond 30 days (must be ignored)
        var tooFar = CreateFlight(3, "J2-103", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(31), 70m, FlightStatus.Scheduled, totalSeats: 10);
        // 4. Full flight via active ticket (must be ignored)
        var full = CreateFlight(4, "J2-104", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(4), 80m, FlightStatus.Scheduled, totalSeats: 1);
        full.Tickets.Add(new Ticket
        {
            TicketNumber = "T-1",
            IsCancelled = false,
            IsDeleted = false,
            Booking = new Booking { Status = BookingStatus.Confirmed, IsDeleted = false }
        });
        // 5. Delayed cheap flight (Prompt requires Status == Scheduled, must be ignored)
        var delayed = CreateFlight(5, "J2-105", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(4), 85m, FlightStatus.Delayed, totalSeats: 10);
        // 6. Valid eligible flight
        var valid = CreateFlight(6, "J2-106", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(7).AddHours(4), 175.5m, FlightStatus.Scheduled, totalSeats: 5);

        _flightRepository.SeedFlights(cancelled, past, tooFar, full, delayed, valid);

        var response = await _sut.ProcessQueryAsync("What is the cheapest flight?", "en");

        Assert.Equal("CheapestFlight", response.Category);
        Assert.Equal("flights.html", response.ActionUrl);
        Assert.Equal("Explore Flights", response.ActionTitle);
        Assert.Contains("J2-106", response.Answer);
        Assert.Contains("175.50 AZN", response.Answer);
        Assert.Contains("17.11.2026 08:00 (Baku time)", response.Answer);
    }

    [Fact]
    public async Task ProcessQueryAsync_CheapestFlight_WhenNoEligibleFlights_ReturnsNotFoundMessage()
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");

        // Only cancelled & past flights seeded
        _flightRepository.SeedFlights(
            CreateFlight(1, "J2-901", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(2), 99m, FlightStatus.Cancelled, totalSeats: 10),
            CreateFlight(2, "J2-902", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(-2), 99m, FlightStatus.Scheduled, totalSeats: 10));

        var azResponse = await _sut.ProcessQueryAsync("ucuz bilet necəyədir?", "az");
        var enResponse = await _sut.ProcessQueryAsync("cheapest flight price", "en");

        Assert.Equal("CheapestFlight", azResponse.Category);
        Assert.Equal("Yaxın 30 gündə boş yeri olan reys tapılmadı.", azResponse.Answer);
        Assert.Equal("flights.html", azResponse.ActionUrl);
        Assert.Equal("Uçuşları Kəşf Et", azResponse.ActionTitle);

        Assert.Equal("CheapestFlight", enResponse.Category);
        Assert.Equal("No flights with available seats were found in the next 30 days.", enResponse.Answer);
        Assert.Equal("Explore Flights", enResponse.ActionTitle);
    }

    [Fact]
    public async Task ProcessQueryAsync_CheapestFlightWithRouteInQuestion_FiltersByAirportAliases()
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı,Baki");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");
        var dxb = CreateAirport(3, "DXB", "Dubai", "Dubai,Dubay");

        _airportRepository.SeedAirports(gyd, ist, dxb);
        _flightRepository.SeedFlights(
            CreateFlight(1, "J2-011", gyd, dxb, FixedNowUtc.UtcDateTime.AddDays(3), 75m, FlightStatus.Scheduled, totalSeats: 10),
            CreateFlight(2, "J2-075", gyd, ist, new DateTime(2026, 11, 14, 9, 15, 0, DateTimeKind.Utc), 139m, FlightStatus.Scheduled, totalSeats: 10));

        var response = await _sut.ProcessQueryAsync("Bakıdan İstanbula ən ucuz", "az");

        Assert.Equal("CheapestFlight", response.Category);
        Assert.Contains("Baku (GYD) → Istanbul (IST)", response.Answer);
        Assert.Contains("J2-075", response.Answer);
        Assert.Contains("139.00 ₼", response.Answer);
        Assert.Contains("14.11.2026 13:15", response.Answer);
    }

    [Theory]
    [InlineData("baqajın qiyməti nə qədərdir", "az", "Baggage")]
    [InlineData("yeməyin qiyməti", "az", "Meals")]
    [InlineData("extra baggage price", "en", "Baggage")]
    [InlineData("ləğv etmək qiyməti nə qədərdir", "az", "Refund")]
    public async Task ProcessQueryAsync_PolicyQuestionWithPriceKeyword_MatchesPolicyTopicInsteadOfCheapestFlight(
        string message,
        string lang,
        string expectedCategory)
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");
        _flightRepository.SeedFlights(
            CreateFlight(1, "J2-500", gyd, ist, FixedNowUtc.UtcDateTime.AddDays(3), 120m, FlightStatus.Scheduled, totalSeats: 10));

        var response = await _sut.ProcessQueryAsync(message, lang);

        Assert.Equal(expectedCategory, response.Category);
    }

    [Fact]
    public async Task ProcessQueryAsync_TicketPriceWithoutPolicyTopic_FallsThroughToCheapestFlight()
    {
        var gyd = CreateAirport(1, "GYD", "Baku", "Baku,Bakı");
        var ist = CreateAirport(2, "IST", "Istanbul", "Istanbul,İstanbul");
        _flightRepository.SeedFlights(
            CreateFlight(1, "J2-500", gyd, ist, new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Utc), 115m, FlightStatus.Scheduled, totalSeats: 10));

        var response = await _sut.ProcessQueryAsync("biletin qiyməti nə qədərdir", "az");

        Assert.Equal("CheapestFlight", response.Category);
        Assert.Contains("J2-500", response.Answer);
        Assert.Contains("115.00 ₼", response.Answer);
    }

    private static Airport CreateAirport(int id, string iata, string city, string aliases) =>
        new()
        {
            Id = id,
            IataCode = iata,
            Name = $"{city} Airport",
            City = city,
            Country = "Test",
            TimeZone = "UTC",
            Aliases = aliases
        };

    private static Flight CreateFlight(
        int id,
        string flightNumber,
        Airport dep,
        Airport arr,
        DateTime departureTimeUtc,
        decimal basePrice,
        FlightStatus status,
        int totalSeats) =>
        new()
        {
            Id = id,
            FlightNumber = flightNumber,
            DepartureAirportId = dep.Id,
            DepartureAirport = dep,
            ArrivalAirportId = arr.Id,
            ArrivalAirport = arr,
            DepartureTimeUtc = departureTimeUtc,
            ArrivalTimeUtc = departureTimeUtc.AddHours(3),
            BasePrice = basePrice,
            Status = status,
            Aircraft = new Aircraft { Id = id, Model = "A320", TailNumber = $"4K-{id}", TotalSeats = totalSeats },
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

    private sealed class FakeAirportRepository : IAirportRepository
    {
        private readonly List<Airport> _airports = [];

        public void SeedAirports(params Airport[] airports) => _airports.AddRange(airports);

        public Task<IReadOnlyList<Airport>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Airport>>(_airports);

        public Task<IReadOnlyList<Airport>> SearchAsync(string? searchTerm, int limit = 10, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<Airport?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Airport>> FindAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Airport?> FirstOrDefaultAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AnyAsync(Expression<Func<Airport, bool>> predicate, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> CountAsync(Expression<Func<Airport, bool>>? predicate = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<Airport> AddAsync(Airport entity, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddRangeAsync(IEnumerable<Airport> entities, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(Airport entity) => throw new NotImplementedException();
        public void Delete(Airport entity) => throw new NotImplementedException();
        public void DeleteRange(IEnumerable<Airport> entities) => throw new NotImplementedException();
    }

    private sealed class FakeFlightRepository : IFlightRepository
    {
        private readonly List<Flight> _flights = [];

        public void SeedFlights(params Flight[] flights) => _flights.AddRange(flights);

        public Task<Flight?> GetCheapestUpcomingFlightAsync(
            DateTime nowUtc,
            DateTime untilUtc,
            IReadOnlyCollection<int>? departureAirportIds = null,
            IReadOnlyCollection<int>? arrivalAirportIds = null,
            CancellationToken cancellationToken = default)
        {
            var query = _flights
                .Where(f => !f.IsDeleted
                            && f.Status == FlightStatus.Scheduled
                            && f.DepartureTimeUtc > nowUtc
                            && f.DepartureTimeUtc <= untilUtc
                            && (f.Aircraft.TotalSeats
                                - f.Tickets.Count(TicketSpecifications.IsActiveCompiled)
                                - f.SeatBlocks.Count(b => !b.IsDeleted)) >= 1);

            if (departureAirportIds is { Count: > 0 })
            {
                query = query.Where(f => departureAirportIds.Contains(f.DepartureAirportId));
            }

            if (arrivalAirportIds is { Count: > 0 })
            {
                query = query.Where(f => arrivalAirportIds.Contains(f.ArrivalAirportId));
            }

            var cheapest = query
                .OrderBy(f => f.BasePrice)
                .ThenBy(f => f.DepartureTimeUtc)
                .ThenBy(f => f.Id)
                .FirstOrDefault();

            return Task.FromResult(cheapest);
        }

        public Task<(IReadOnlyList<DTOs.Flight.FlightDto> Items, int TotalCount)> SearchFlightsAsync(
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
