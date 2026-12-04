using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetUnreadContactCount;

public record GetUnreadContactCountQuery : IRequest<ApiResponse<ContactUnreadCountDto>>;
