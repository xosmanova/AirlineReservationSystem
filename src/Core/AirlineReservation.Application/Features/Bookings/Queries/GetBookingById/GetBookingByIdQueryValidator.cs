using FluentValidation;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBookingById;

public class GetBookingByIdQueryValidator : AbstractValidator<GetBookingByIdQuery>
{
    public GetBookingByIdQueryValidator()
    {
        RuleFor(x => x.BookingId)
            .GreaterThan(0)
            .WithMessage("Rezervasiya ID-si müsbət ədəd olmalıdır.");
    }
}
