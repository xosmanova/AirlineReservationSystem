using AirlineReservation.Application.Common.Models;
using MediatR;

namespace AirlineReservation.Application.Features.Contact.Commands.DeleteContactMessage;

public record DeleteContactMessageCommand(int Id) : IRequest<ApiResponse<bool>>;
