using FluentValidation;

namespace AirlineReservation.Application.Features.Flights.Commands.CreateFlight;

public class CreateFlightCommandValidator : AbstractValidator<CreateFlightCommand>
{
    public CreateFlightCommandValidator()
    {
        RuleFor(x => x.FlightNumber)
            .NotEmpty().WithMessage("Uçuş nömrəsi mütləqdir.")
            .Length(3, 15).WithMessage("Uçuş nömrəsi 3 ilə 15 simvol arasında olmalıdır.")
            .Matches("^[A-Z0-9]{2,3}-[0-9]{1,5}$").WithMessage("Uçuş nömrəsi standart aviasiya formatında olmalıdır (Məs: J2-075, TK-338).");

        RuleFor(x => x.AirlineId)
            .GreaterThan(0).WithMessage("Düzgün aviaşirkət seçilməlidir.");

        RuleFor(x => x.AircraftId)
            .GreaterThan(0).WithMessage("Düzgün təyyarə seçilməlidir.");

        RuleFor(x => x.DepartureAirportId)
            .GreaterThan(0).WithMessage("Düzgün qalxış hava limanı seçilməlidir.");

        RuleFor(x => x.ArrivalAirportId)
            .GreaterThan(0).WithMessage("Düzgün eniş hava limanı seçilməlidir.")
            .NotEqual(x => x.DepartureAirportId).WithMessage("Qalxış və eniş hava limanları eyni ola bilməz.");

        RuleFor(x => x.DepartureTimeUtc)
            .NotEmpty().WithMessage("Qalxış vaxtı mütləqdir.");

        RuleFor(x => x.ArrivalTimeUtc)
            .NotEmpty().WithMessage("Eniş vaxtı mütləqdir.")
            .GreaterThan(x => x.DepartureTimeUtc).WithMessage("Eniş vaxtı qalxış vaxtından sonra olmalıdır.");

        RuleFor(x => x.BasePrice)
            .GreaterThan(0).WithMessage("Baza qiyməti 0-dan böyük olmalıdır.");

        RuleFor(x => x.Stops)
            .GreaterThanOrEqualTo(0).WithMessage("Dayanacaq sayı mənfi ola bilməz.");
    }
}
