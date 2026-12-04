using FluentValidation;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetBoardingPass;

public class GetBoardingPassQueryValidator : AbstractValidator<GetBoardingPassQuery>
{
    public GetBoardingPassQueryValidator()
    {
        RuleFor(q => q.BookingId)
            .GreaterThan(0)
            .WithMessage("Booking identifier must be a positive integer.");

        When(q => q.TicketId.HasValue, () =>
        {
            RuleFor(q => q.TicketId!.Value)
                .GreaterThan(0)
                .WithMessage("Ticket identifier must be a positive integer when provided.");
        });
    }
}
