using AirlineReservation.Application.DTOs.Contact;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Features.Contact;

internal static class ContactMessageMapping
{
    public static ContactMessageDto ToDto(this ContactMessage message) => new()
    {
        Id = message.Id,
        Name = message.Name,
        Email = message.Email,
        Subject = message.Subject,
        Message = message.Message,
        CreatedAtUtc = message.CreatedAt,
        IsRead = message.IsRead,
        ReadAtUtc = message.ReadAtUtc
    };
}
