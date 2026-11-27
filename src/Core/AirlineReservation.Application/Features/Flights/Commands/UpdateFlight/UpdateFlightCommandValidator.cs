using FluentValidation;

namespace AirlineReservation.Application.Features.Flights.Commands.UpdateFlight;

public class UpdateFlightCommandValidator : AbstractValidator<UpdateFlightCommand>
{
    public UpdateFlightCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Düzgün uçuş ID-si tələb olunur.");

        RuleFor(x => x.AircraftId)
            .GreaterThan(0).WithMessage("Düzgün təyyarə seçilməlidir.");

        RuleFor(x => x.DepartureTimeUtc)
            .NotEmpty().WithMessage("Qalxış vaxtı mütləqdir.");

        RuleFor(x => x.ArrivalTimeUtc)
            .NotEmpty().WithMessage("Eniş vaxtı mütləqdir.")
            .GreaterThan(x => x.DepartureTimeUtc).WithMessage("Eniş vaxtı qalxış vaxtından sonra olmalıdır.");

        RuleFor(x => x.BasePrice)
            .GreaterThan(0).WithMessage("Baza qiyməti 0-dan böyük olmalıdır.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Düzgün uçuş statusu tələb olunur.");
    }
}
