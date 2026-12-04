using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetContactMessages;

public class GetContactMessagesQueryHandler : IRequestHandler<GetContactMessagesQuery, ApiResponse<PagedResult<ContactMessageDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetContactMessagesQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ApiResponse<PagedResult<ContactMessageDto>>> Handle(GetContactMessagesQuery request, CancellationToken cancellationToken)
    {
        var page = await _unitOfWork.ContactMessages.GetPagedAsync(
            request.UnreadOnly, request.Page, request.PageSize, cancellationToken);

        var result = new PagedResult<ContactMessageDto>(
            page.Items.Select(m => m.ToDto()).ToList(),
            page.TotalCount,
            page.Page,
            page.PageSize);

        return ApiResponse<PagedResult<ContactMessageDto>>.SuccessResult(result, "Mesajlar yükləndi.");
    }
}
