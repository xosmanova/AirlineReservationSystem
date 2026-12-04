using System.Linq.Expressions;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Application.Features.Contact.Commands.CreateContactMessage;
using AirlineReservation.Application.Features.Contact.Commands.DeleteContactMessage;
using AirlineReservation.Application.Features.Contact.Commands.MarkContactMessageRead;
using AirlineReservation.Application.Features.Contact.Queries.GetContactMessageById;
using AirlineReservation.Application.Features.Contact.Queries.GetContactMessages;
using AirlineReservation.Application.Features.Contact.Queries.GetUnreadContactCount;
using AirlineReservation.Domain.Common;
using AirlineReservation.Domain.Entities;
using Xunit;

namespace AirlineReservation.Application.Tests.Features.Contact;

public class ContactFeatureTests
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 4, 9, 15, 0, TimeSpan.Zero);

    private sealed class FakeClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeContactMessageRepository : IContactMessageRepository
    {
        public List<ContactMessage> Messages { get; } = [];
        public int UpdateCalls { get; private set; }

        private IEnumerable<ContactMessage> Visible => Messages.Where(m => !m.IsDeleted);

        public Task<PagedResult<ContactMessage>> GetPagedAsync(bool unreadOnly, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var query = Visible.Where(m => !unreadOnly || !m.IsRead).OrderByDescending(m => m.CreatedAt).ToList();
            var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Task.FromResult(new PagedResult<ContactMessage>(items, query.Count, page, pageSize));
        }

        public Task<int> CountUnreadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(Visible.Count(m => !m.IsRead));

        public Task<ContactMessage?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult(Visible.FirstOrDefault(m => m.Id == id));

        public Task<ContactMessage> AddAsync(ContactMessage entity, CancellationToken cancellationToken = default)
        {
            entity.Id = Messages.Count + 1;
            Messages.Add(entity);
            return Task.FromResult(entity);
        }

        public void Update(ContactMessage entity) => UpdateCalls++;
        public void Delete(ContactMessage entity) => entity.IsDeleted = true;

        public Task<IReadOnlyList<ContactMessage>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ContactMessage>>(Visible.ToList());
        public Task<IReadOnlyList<ContactMessage>> FindAsync(Expression<Func<ContactMessage, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ContactMessage>>(Visible.Where(predicate.Compile()).ToList());
        public Task<ContactMessage?> FirstOrDefaultAsync(Expression<Func<ContactMessage, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(Visible.FirstOrDefault(predicate.Compile()));
        public Task<bool> AnyAsync(Expression<Func<ContactMessage, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(Visible.Any(predicate.Compile()));
        public Task<int> CountAsync(Expression<Func<ContactMessage, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(predicate == null ? Visible.Count() : Visible.Count(predicate.Compile()));
        public Task AddRangeAsync(IEnumerable<ContactMessage> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void DeleteRange(IEnumerable<ContactMessage> entities) { foreach (var e in entities) e.IsDeleted = true; }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public FakeContactMessageRepository ContactRepo { get; } = new();
        public int SaveCalls { get; private set; }
        public IContactMessageRepository ContactMessages => ContactRepo;

        public IFlightRepository Flights => throw new NotImplementedException();
        public IBookingRepository Bookings => throw new NotImplementedException();
        public ISeatRepository Seats => throw new NotImplementedException();
        public IAirportRepository Airports => throw new NotImplementedException();
        public IAirlineRepository Airlines => throw new NotImplementedException();
        public ISeatHoldRepository SeatHolds => throw new NotImplementedException();

        public IGenericRepository<T> Repository<T>() where T : BaseEntity => throw new NotImplementedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { SaveCalls++; return Task.FromResult(1); }
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private static ContactMessage Message(int id, bool isRead, int minutesAgo) => new()
    {
        Id = id,
        Name = $"Göndərən {id}",
        Email = $"user{id}@mail.az",
        Subject = ContactSubjects.Booking,
        Message = "Rezervasiya ilə bağlı sualım var.",
        IsRead = isRead,
        CreatedAt = FixedUtcNow.UtcDateTime.AddMinutes(-minutesAgo)
    };

    // ---------- Create ----------

    [Fact]
    public async Task Create_NormalizesInput_AndUsesTimeProvider()
    {
        var uow = new FakeUnitOfWork();
        var handler = new CreateContactMessageCommandHandler(uow, new FakeClock(FixedUtcNow));

        var result = await handler.Handle(new CreateContactMessageCommand(new CreateContactMessageDto
        {
            Name = "  Leyla Məmmədova ",
            Email = "  Leyla.Mammadova@Mail.AZ ",
            Subject = ContactSubjects.Refund,
            Message = "  Biletimi necə qaytara bilərəm?  "
        }), CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);

        var saved = Assert.Single(uow.ContactRepo.Messages);
        Assert.Equal("Leyla Məmmədova", saved.Name);
        Assert.Equal("leyla.mammadova@mail.az", saved.Email);
        Assert.Equal("Biletimi necə qaytara bilərəm?", saved.Message);
        Assert.Equal(ContactSubjects.Refund, saved.Subject);
        Assert.False(saved.IsRead);
        Assert.Equal(FixedUtcNow.UtcDateTime, saved.CreatedAt);
        Assert.Equal(1, uow.SaveCalls);

        Assert.Equal(saved.Id, result.Data!.Id);
        Assert.Equal(FixedUtcNow.UtcDateTime, result.Data.CreatedAtUtc);
    }

    // ---------- Validator ----------

    private static CreateContactMessageDto ValidDto() => new()
    {
        Name = "Əli Əliyev",
        Email = "ali@example.az",
        Subject = ContactSubjects.Booking,
        Message = "Rezervasiyamı dəyişmək istəyirəm."
    };

    private static List<string> Validate(CreateContactMessageDto dto)
        => new CreateContactMessageCommandValidator()
            .Validate(new CreateContactMessageCommand(dto))
            .Errors.Select(e => e.PropertyName).ToList();

    [Fact]
    public void Validator_AcceptsValidPayload()
    {
        Assert.Empty(Validate(ValidDto()));
    }

    [Theory]
    [InlineData("booking")]
    [InlineData("seats")]
    [InlineData("baggage")]
    [InlineData("payment")]
    [InlineData("refund")]
    [InlineData("ticket")]
    [InlineData("other")]
    public void Validator_AcceptsEveryAllowedSubject(string subject)
    {
        var dto = ValidDto();
        dto.Subject = subject;
        Assert.Empty(Validate(dto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Booking")]
    [InlineData("complaint")]
    [InlineData(" booking")]
    public void Validator_RejectsUnknownSubject(string subject)
    {
        var dto = ValidDto();
        dto.Subject = subject;
        Assert.Contains("Dto.Subject", Validate(dto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plainaddress")]
    [InlineData("a@b")]
    [InlineData("a@@b.az")]
    [InlineData("ad soyad@mail.az")]
    [InlineData("user@.az")]
    [InlineData("user@mail.a")]
    public void Validator_RejectsInvalidEmail(string email)
    {
        var dto = ValidDto();
        dto.Email = email;
        Assert.Contains("Dto.Email", Validate(dto));
    }

    [Fact]
    public void Validator_RejectsTooLongEmail()
    {
        var dto = ValidDto();
        dto.Email = new string('a', ContactMessage.EmailMaxLength) + "@mail.az";
        Assert.Contains("Dto.Email", Validate(dto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Validator_RejectsMissingOrShortName(string name)
    {
        var dto = ValidDto();
        dto.Name = name;
        Assert.Contains("Dto.Name", Validate(dto));
    }

    [Fact]
    public void Validator_LengthLimits_AreInclusive()
    {
        var dto = ValidDto();
        dto.Name = new string('a', ContactMessage.NameMaxLength);
        dto.Message = new string('m', ContactMessage.MessageMaxLength);
        Assert.Empty(Validate(dto));

        dto.Name = new string('a', ContactMessage.NameMaxLength + 1);
        dto.Message = new string('m', ContactMessage.MessageMaxLength + 1);
        var errors = Validate(dto);
        Assert.Contains("Dto.Name", errors);
        Assert.Contains("Dto.Message", errors);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Salam")]
    [InlineData("    qısa    ")]
    public void Validator_RejectsMissingOrShortMessage(string message)
    {
        var dto = ValidDto();
        dto.Message = message;
        Assert.Contains("Dto.Message", Validate(dto));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void ListValidator_RejectsInvalidPaging(int page, int pageSize)
    {
        var result = new GetContactMessagesQueryValidator().Validate(new GetContactMessagesQuery(false, page, pageSize));
        Assert.False(result.IsValid);
    }

    // ---------- Queries ----------

    [Fact]
    public async Task GetMessages_UnreadOnly_ReturnsNewestFirst_AndMapsCreatedAtUtc()
    {
        var uow = new FakeUnitOfWork();
        uow.ContactRepo.Messages.AddRange([Message(1, false, 30), Message(2, true, 20), Message(3, false, 10)]);
        var handler = new GetContactMessagesQueryHandler(uow);

        var result = await handler.Handle(new GetContactMessagesQuery(UnreadOnly: true, Page: 1, PageSize: 20), CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.TotalCount);
        Assert.Equal([3, 1], result.Data.Items.Select(m => m.Id));
        Assert.Equal(FixedUtcNow.UtcDateTime.AddMinutes(-10), result.Data.Items[0].CreatedAtUtc);
    }

    [Fact]
    public async Task GetUnreadCount_IgnoresReadAndDeletedMessages()
    {
        var uow = new FakeUnitOfWork();
        var deleted = Message(3, false, 5);
        deleted.IsDeleted = true;
        uow.ContactRepo.Messages.AddRange([Message(1, false, 30), Message(2, true, 20), deleted]);

        var result = await new GetUnreadContactCountQueryHandler(uow).Handle(new GetUnreadContactCountQuery(), CancellationToken.None);

        Assert.Equal(1, result.Data!.UnreadCount);
    }

    [Fact]
    public async Task GetById_Missing_ThrowsNotFound()
    {
        var handler = new GetContactMessageByIdQueryHandler(new FakeUnitOfWork());
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new GetContactMessageByIdQuery(42), CancellationToken.None));
    }

    // ---------- Mark read ----------

    [Fact]
    public async Task MarkRead_SetsReadState_WithTimeProvider()
    {
        var uow = new FakeUnitOfWork();
        uow.ContactRepo.Messages.Add(Message(1, false, 60));
        var handler = new MarkContactMessageReadCommandHandler(uow, new FakeClock(FixedUtcNow));

        var result = await handler.Handle(new MarkContactMessageReadCommand(1), CancellationToken.None);

        Assert.True(result.Data!.IsRead);
        Assert.Equal(FixedUtcNow.UtcDateTime, result.Data.ReadAtUtc);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task MarkRead_AlreadyRead_IsIdempotent_AndKeepsFirstReadTime()
    {
        var uow = new FakeUnitOfWork();
        var message = Message(1, true, 60);
        var firstRead = FixedUtcNow.UtcDateTime.AddMinutes(-30);
        message.ReadAtUtc = firstRead;
        uow.ContactRepo.Messages.Add(message);
        var handler = new MarkContactMessageReadCommandHandler(uow, new FakeClock(FixedUtcNow));

        var result = await handler.Handle(new MarkContactMessageReadCommand(1), CancellationToken.None);

        Assert.Equal(firstRead, result.Data!.ReadAtUtc);
        Assert.Equal(0, uow.SaveCalls);
        Assert.Equal(0, uow.ContactRepo.UpdateCalls);
    }

    [Fact]
    public async Task MarkRead_Missing_ThrowsNotFound()
    {
        var handler = new MarkContactMessageReadCommandHandler(new FakeUnitOfWork(), new FakeClock(FixedUtcNow));
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new MarkContactMessageReadCommand(7), CancellationToken.None));
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_SoftDeletesMessage()
    {
        var uow = new FakeUnitOfWork();
        uow.ContactRepo.Messages.Add(Message(1, false, 5));
        var handler = new DeleteContactMessageCommandHandler(uow);

        var result = await handler.Handle(new DeleteContactMessageCommand(1), CancellationToken.None);

        Assert.True(result.Data);
        Assert.True(uow.ContactRepo.Messages[0].IsDeleted);
        Assert.Equal(1, uow.SaveCalls);
    }

    [Fact]
    public async Task Delete_Missing_ThrowsNotFound()
    {
        var handler = new DeleteContactMessageCommandHandler(new FakeUnitOfWork());
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new DeleteContactMessageCommand(99), CancellationToken.None));
    }
}
