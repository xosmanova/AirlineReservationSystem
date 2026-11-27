using FluentValidation;

namespace AirlineReservation.Application.Features.Airlines.Commands.CreateAirline;

public class CreateAirlineCommandValidator : AbstractValidator<CreateAirlineCommand>
{
    public CreateAirlineCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Aviaşirkət IATA kodu mütləqdir.")
            .Length(2, 3).WithMessage("Aviaşirkət kodu 2 və ya 3 simvol olmalıdır.")
            .Matches("^[A-Z0-9]{2,3}$").WithMessage("Aviaşirkət kodu yalnız böyük latın hərfləri və rəqəmlərdən ibarət olmalıdır.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Aviaşirkətin adı mütləqdir.")
            .MinimumLength(2).WithMessage("Aviaşirkət adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(100).WithMessage("Aviaşirkət adı 100 simvoldan çox ola bilməz.");

        RuleFor(x => x.LogoUrl)
            .MaximumLength(500).WithMessage("Logo linki 500 simvoldan çox ola bilməz.")
            .Must(uri => string.IsNullOrEmpty(uri) || Uri.TryCreate(uri, UriKind.Absolute, out _))
            .WithMessage("Logo URL düzgün veb formatında olmalıdır.");
    }
}
