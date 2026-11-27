using FluentValidation;

namespace AirlineReservation.Application.Features.Airports.Commands.CreateAirport;

public class CreateAirportCommandValidator : AbstractValidator<CreateAirportCommand>
{
    public CreateAirportCommandValidator()
    {
        RuleFor(x => x.IataCode)
            .NotEmpty().WithMessage("IATA kodu mütləqdir.")
            .Length(3).WithMessage("IATA kodu dəqiq 3 simvol olmalıdır.")
            .Matches("^[A-Z]{3}$").WithMessage("IATA kodu yalnız 3 böyük latın hərfindən ibarət olmalıdır (Məs: GYD).");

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
