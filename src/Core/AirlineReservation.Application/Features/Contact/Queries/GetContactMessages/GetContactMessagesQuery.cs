using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetContactMessages;

public record GetContactMessagesQuery(bool UnreadOnly = false, int Page = 1, int PageSize = 20)
    : IRequest<ApiResponse<PagedResult<ContactMessageDto>>>;
