using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Queries.GetContactMessageById;

public record GetContactMessageByIdQuery(int Id) : IRequest<ApiResponse<ContactMessageDto>>;
