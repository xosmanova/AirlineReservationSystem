using FluentValidation;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlightStatus;

public class UpdateFlightStatusCommandValidator : AbstractValidator<UpdateFlightStatusCommand>
{
    public UpdateFlightStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Reys ID-si müsbət olmalıdır.");

        // A missing or unknown value (0, 99) would otherwise be saved as a status string
        RuleFor(x => x.Status).IsInEnum().WithMessage("Naməlum reys statusu.");
    }
}
