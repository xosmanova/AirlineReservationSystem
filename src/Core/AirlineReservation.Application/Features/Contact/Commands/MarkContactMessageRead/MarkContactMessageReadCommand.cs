using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.DTOs.Contact;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.MarkContactMessageRead;

public record MarkContactMessageReadCommand(int Id) : IRequest<ApiResponse<ContactMessageDto>>;
