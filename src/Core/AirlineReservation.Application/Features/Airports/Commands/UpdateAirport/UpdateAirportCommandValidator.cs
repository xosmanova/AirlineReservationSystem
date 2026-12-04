using FluentValidation;

namespace AirlineReservation.Application.Features.Airports.Commands.UpdateAirport;

public class UpdateAirportCommandValidator : AbstractValidator<UpdateAirportCommand>
{
    public UpdateAirportCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Düzgün hava limanı ID-si tələb olunur.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Hava limanının adı mütləqdir.")
            .MinimumLength(2).WithMessage("Hava limanı adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(150).WithMessage("Hava limanı adı 150 simvoldan çox ola bilməz.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("Şəhər adı mütləqdir.")
            .MinimumLength(2).WithMessage("Şəhər adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(100).WithMessage("Şəhər adı 100 simvoldan çox ola bilməz.");

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("Ölkə adı mütləqdir.")
            .MinimumLength(2).WithMessage("Ölkə adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(100).WithMessage("Ölkə adı 100 simvoldan çox ola bilməz.");

        RuleFor(x => x.TimeZone)
            .NotEmpty().WithMessage("Saat qurşağı mütləqdir.")
            .MaximumLength(50).WithMessage("Saat qurşağı 50 simvoldan çox ola bilməz.");

        RuleFor(x => x.Aliases)
            .MaximumLength(500).WithMessage("Axtarış alias-ları 500 simvoldan çox ola bilməz.");
    }
}
