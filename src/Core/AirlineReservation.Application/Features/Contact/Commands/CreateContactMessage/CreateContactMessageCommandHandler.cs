using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Domain.Entities;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.CreateContactMessage;

public class CreateContactMessageCommandHandler : IRequestHandler<CreateContactMessageCommand, ApiResponse<ContactMessageReceiptDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CreateContactMessageCommandHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<ContactMessageReceiptDto>> Handle(CreateContactMessageCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Dto);

        var message = new ContactMessage
        {
            Name = request.Dto.Name.Trim(),
            Email = request.Dto.Email.Trim().ToLowerInvariant(),
            Subject = request.Dto.Subject,
            Message = request.Dto.Message.Trim(),
            IsRead = false,
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        await _unitOfWork.ContactMessages.AddAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var receipt = new ContactMessageReceiptDto { Id = message.Id, CreatedAtUtc = message.CreatedAt };
        return ApiResponse<ContactMessageReceiptDto>.SuccessResult(receipt, "Mesajınız qəbul edildi.", 201);
    }
}
