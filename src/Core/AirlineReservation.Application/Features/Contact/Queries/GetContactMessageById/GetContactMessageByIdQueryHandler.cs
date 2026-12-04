using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetContactMessageById;

public class GetContactMessageByIdQueryHandler : IRequestHandler<GetContactMessageByIdQuery, ApiResponse<ContactMessageDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetContactMessageByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<ContactMessageDto>> Handle(GetContactMessageByIdQuery request, CancellationToken cancellationToken)
    {
        var message = await _unitOfWork.ContactMessages.GetByIdAsync(request.Id, cancellationToken)
                      ?? throw new NotFoundException($"Mesaj tapılmadı: ID {request.Id}");

        return ApiResponse<ContactMessageDto>.SuccessResult(message.ToDto(), "Mesaj yükləndi.");
    }
}
