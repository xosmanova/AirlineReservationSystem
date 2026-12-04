using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.MarkContactMessageRead;

public class MarkContactMessageReadCommandHandler : IRequestHandler<MarkContactMessageReadCommand, ApiResponse<ContactMessageDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public MarkContactMessageReadCommandHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ApiResponse<ContactMessageDto>> Handle(MarkContactMessageReadCommand request, CancellationToken cancellationToken)
    {
        var message = await _unitOfWork.ContactMessages.GetByIdAsync(request.Id, cancellationToken)
                      ?? throw new NotFoundException($"Mesaj tapılmadı: ID {request.Id}");

        // Idempotent: the first read time is kept.
        if (!message.IsRead)
        {
            message.IsRead = true;
            message.ReadAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            _unitOfWork.ContactMessages.Update(message);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return ApiResponse<ContactMessageDto>.SuccessResult(message.ToDto(), "Mesaj oxundu kimi qeyd edildi.");
    }
}
