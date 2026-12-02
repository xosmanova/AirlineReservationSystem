using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Review;
using AirlineReservation.Application.Features.Reviews.Commands.CreateReview;
using AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;
using AirlineReservation.Application.Features.Reviews.Queries.GetApprovedReviews;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Reviews;

public class ReviewFeatureTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 11, 20, 14, 0, 0, TimeSpan.Zero);

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeReviewRepository : IReviewRepository
    {
        public List<Review> Reviews { get; } = [];

        public Task<IReadOnlyList<Review>> GetApprovedReviewsAsync(int limit = 10, CancellationToken cancellationToken = default)
        {
            var approved = Reviews.Where(r => r.Status == ReviewStatus.Approved)
                .OrderByDescending(r => r.CreatedAt)
                .Take(limit)
                .ToList();
            return Task.FromResult<IReadOnlyList<Review>>(approved);
        }

        public Task<IReadOnlyList<Review>> GetPendingReviewsAsync(CancellationToken cancellationToken = default)
        {
            var pending = Reviews.Where(r => r.Status == ReviewStatus.Pending).ToList();
            return Task.FromResult<IReadOnlyList<Review>>(pending);
        }

        public Task<IReadOnlyList<Review>> GetAllReviewsAsync(ReviewStatus? status = null, CancellationToken cancellationToken = default)
        {
            var query = Reviews.AsEnumerable();
            if (status.HasValue) query = query.Where(r => r.Status == status.Value);
            return Task.FromResult<IReadOnlyList<Review>>(query.ToList());
        }

        public Task<Review?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Reviews.FirstOrDefault(r => r.Id == id));
        }

        public Task<Review> AddAsync(Review entity, CancellationToken cancellationToken = default)
        {
            entity.Id = Reviews.Count + 1;
            Reviews.Add(entity);
            return Task.FromResult(entity);
        }

        public void Update(Review entity)
        {
            var index = Reviews.FindIndex(r => r.Id == entity.Id);
            if (index >= 0) Reviews[index] = entity;
        }

        public Task<IReadOnlyList<Review>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Review>>(Reviews);
        public Task<IReadOnlyList<Review>> FindAsync(Expression<Func<Review, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Review>>(Reviews.Where(predicate.Compile()).ToList());
        public Task<Review?> FirstOrDefaultAsync(Expression<Func<Review, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(Reviews.FirstOrDefault(predicate.Compile()));
        public Task<bool> AnyAsync(Expression<Func<Review, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(Reviews.Any(predicate.Compile()));
        public Task<int> CountAsync(Expression<Func<Review, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(predicate == null ? Reviews.Count : Reviews.Count(predicate.Compile()));
        public Task AddRangeAsync(IEnumerable<Review> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Delete(Review entity) => Reviews.Remove(entity);
        public void DeleteRange(IEnumerable<Review> entities) { foreach (var e in entities) Reviews.Remove(e); }
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public List<Booking> Bookings { get; } = [];

        public Task<Booking?> GetByIdWithDetailsAsync(int id, bool trackChanges = true, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.FirstOrDefault(b => b.Id == id));
        public Task<Booking?> GetByPnrWithDetailsAsync(string pnrCode, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.FirstOrDefault(b => b.PnrCode == pnrCode));
        public Task<IReadOnlyList<Booking>> GetBookingsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Booking>>(Bookings.Where(b => b.UserId == userId).ToList());
        public Task<IReadOnlyList<Booking>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Booking>>(Bookings);
        public Task<bool> PnrExistsAsync(string pnrCode, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.Any(b => b.PnrCode == pnrCode));

        public Task<Booking?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.FirstOrDefault(b => b.Id == id));
        public Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Booking>>(Bookings);
        public Task<IReadOnlyList<Booking>> FindAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Booking>>(Bookings.Where(predicate.Compile()).ToList());
        public Task<Booking?> FirstOrDefaultAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.FirstOrDefault(predicate.Compile()));
        public Task<bool> AnyAsync(Expression<Func<Booking, bool>> predicate, CancellationToken cancellationToken = default)
            => Task.FromResult(Bookings.Any(predicate.Compile()));
        public Task<int> CountAsync(Expression<Func<Booking, bool>>? predicate = null, CancellationToken cancellationToken = default)
            => Task.FromResult(predicate == null ? Bookings.Count : Bookings.Count(predicate.Compile()));
        public Task<Booking> AddAsync(Booking entity, CancellationToken cancellationToken = default)
        {
            Bookings.Add(entity);
            return Task.FromResult(entity);
        }
        public Task AddRangeAsync(IEnumerable<Booking> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Update(Booking entity) { }
        public void Delete(Booking entity) => Bookings.Remove(entity);
        public void DeleteRange(IEnumerable<Booking> entities) { foreach (var e in entities) Bookings.Remove(e); }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public FakeReviewRepository ReviewRepo { get; } = new();
        public FakeBookingRepository BookingRepo { get; } = new();
        public IReviewRepository Reviews => ReviewRepo;

        public IFlightRepository Flights => throw new NotImplementedException();
        public IBookingRepository Bookings => BookingRepo;
        public ISeatRepository Seats => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    [Fact]
    public async Task CreateReview_UserWithConfirmedBooking_CreatesReviewWithPendingStatus()
    {
        var userId = Guid.NewGuid();
        var uow = new FakeUnitOfWork();
        uow.BookingRepo.Bookings.Add(new Booking
        {
            Id = 1,
            UserId = userId,
            PnrCode = "ABC123",
            Status = BookingStatus.Confirmed
        });
        var handler = new CreateReviewCommandHandler(uow);

        var command = new CreateReviewCommand(userId, new CreateReviewDto
        {
            PassengerName = "Tural Abbasov",
            FlightNumber = "J2-101",
            Rating = 5,
            Comment = "Möhtəşəm uçuş təcrübəsi! Xidmət və vaxtında qalxış çox bəyənildi."
        });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Pending", result.Data!.Status);
        Assert.Equal("Tural Abbasov", result.Data.PassengerName);
        Assert.Equal(5, result.Data.Rating);
        Assert.Single(uow.ReviewRepo.Reviews);
    }

    [Fact]
    public async Task CreateReview_UserWithoutConfirmedBooking_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var uow = new FakeUnitOfWork();
        var handler = new CreateReviewCommandHandler(uow);

        var command = new CreateReviewCommand(userId, new CreateReviewDto
        {
            PassengerName = "Tural Abbasov",
            Rating = 5,
            Comment = "Sifarişsiz rəy yazmaq mümkün olmamalıdır."
        });

        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(uow.ReviewRepo.Reviews);
    }

    [Fact]
    public async Task CreateReview_UserWithOnlyCancelledBooking_ThrowsForbiddenException()
    {
        var userId = Guid.NewGuid();
        var uow = new FakeUnitOfWork();
        uow.BookingRepo.Bookings.Add(new Booking
        {
            Id = 1,
            UserId = userId,
            PnrCode = "CANC12",
            Status = BookingStatus.Cancelled
        });
        var handler = new CreateReviewCommandHandler(uow);

        var command = new CreateReviewCommand(userId, new CreateReviewDto
        {
            PassengerName = "Tural Abbasov",
            Rating = 4,
            Comment = "Ləğv edilmiş rezervasiya ilə rəy yazıla bilməz."
        });

        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(uow.ReviewRepo.Reviews);
    }

    [Fact]
    public async Task CreateReview_UserWithCompletedBooking_CreatesReviewWithPendingStatus()
    {
        var userId = Guid.NewGuid();
        var uow = new FakeUnitOfWork();
        uow.BookingRepo.Bookings.Add(new Booking
        {
            Id = 1,
            UserId = userId,
            PnrCode = "CMP789",
            Status = BookingStatus.Completed
        });
        var handler = new CreateReviewCommandHandler(uow);

        var command = new CreateReviewCommand(userId, new CreateReviewDto
        {
            PassengerName = "Leyla Məmmədova",
            FlightNumber = "J2-204",
            Rating = 5,
            Comment = "Uçuşumuz uğurla başa çatdı, heyətə təşəkkürlər!"
        });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Pending", result.Data!.Status);
        Assert.Single(uow.ReviewRepo.Reviews);
    }

    [Fact]
    public async Task ModerateReview_ApproveReview_UpdatesStatusToApprovedAndSetsTimestamp()
    {
        var uow = new FakeUnitOfWork();
        var clock = new FakeClock(FixedUtcNow);
        var review = new Review
        {
            Id = 1,
            PassengerName = "Aysel Karimova",
            FlightNumber = "TK-332",
            Rating = 5,
            Comment = "Hər şey yüksək səviyyədə idi.",
            Status = ReviewStatus.Pending
        };
        uow.ReviewRepo.Reviews.Add(review);

        var handler = new ModerateReviewCommandHandler(uow, clock);
        var command = new ModerateReviewCommand(1, new ModerateReviewDto
        {
            Status = ReviewStatus.Approved,
            ModeratorNotes = "Məzmun uyğundur."
        });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("Approved", result.Data!.Status);
        Assert.Equal(FixedUtcNow.UtcDateTime, review.ModeratedAtUtc);
        Assert.Equal("Məzmun uyğundur.", review.ModeratorNotes);
    }

    [Fact]
    public async Task ModerateReview_NonExistentReview_ThrowsNotFoundException()
    {
        var uow = new FakeUnitOfWork();
        var clock = new FakeClock(FixedUtcNow);
        var handler = new ModerateReviewCommandHandler(uow, clock);

        var command = new ModerateReviewCommand(999, new ModerateReviewDto { Status = ReviewStatus.Approved });

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task GetApprovedReviews_ReturnsOnlyApprovedReviews()
    {
        var uow = new FakeUnitOfWork();
        uow.ReviewRepo.Reviews.AddRange(
        [
            new Review { Id = 1, PassengerName = "P1", Comment = "Super", Rating = 5, Status = ReviewStatus.Approved },
            new Review { Id = 2, PassengerName = "P2", Comment = "Pending comment", Rating = 4, Status = ReviewStatus.Pending },
            new Review { Id = 3, PassengerName = "P3", Comment = "Rejected comment", Rating = 1, Status = ReviewStatus.Rejected },
            new Review { Id = 4, PassengerName = "P4", Comment = "Great flight", Rating = 5, Status = ReviewStatus.Approved }
        ]);

        var handler = new GetApprovedReviewsQueryHandler(uow);
        var result = await handler.Handle(new GetApprovedReviewsQuery(10), CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data!.Count);
        Assert.All(result.Data, r => Assert.Equal("Approved", r.Status));
    }

    [Theory]
    [InlineData("", 5, "Comment here", false)] // Empty name
    [InlineData("Valid Name", 0, "Comment here", false)] // Rating 0
    [InlineData("Valid Name", 6, "Comment here", false)] // Rating 6
    [InlineData("Valid Name", 5, "Hi", false)] // Comment too short
    [InlineData("Valid Name", 5, "Good service and flight", true)] // Valid
    public void CreateReviewValidator_ValidatesInputsCorrectly(string name, int rating, string comment, bool expectedValid)
    {
        var validator = new CreateReviewCommandValidator();
        var command = new CreateReviewCommand(Guid.NewGuid(), new CreateReviewDto
        {
            PassengerName = name,
            Rating = rating,
            Comment = comment
        });

        var validationResult = validator.Validate(command);
        Assert.Equal(expectedValid, validationResult.IsValid);
    }
}
