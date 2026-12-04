using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetUnreadContactCount;

public class GetUnreadContactCountQueryHandler : IRequestHandler<GetUnreadContactCountQuery, ApiResponse<ContactUnreadCountDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUnreadContactCountQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<ContactUnreadCountDto>> Handle(GetUnreadContactCountQuery request, CancellationToken cancellationToken)
    {
        var count = await _unitOfWork.ContactMessages.CountUnreadAsync(cancellationToken);
        return ApiResponse<ContactUnreadCountDto>.SuccessResult(new ContactUnreadCountDto { UnreadCount = count });
    }
}
