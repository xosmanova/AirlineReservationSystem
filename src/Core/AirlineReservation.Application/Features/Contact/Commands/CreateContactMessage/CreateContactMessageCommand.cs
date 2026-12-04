using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.CreateContactMessage;

public record CreateContactMessageCommand(CreateContactMessageDto Dto) : IRequest<ApiResponse<ContactMessageReceiptDto>>;
