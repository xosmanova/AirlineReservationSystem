using FluentValidation;

namespace AirlineReservation.Application.Features.Airlines.Commands.UpdateAirline;

public class UpdateAirlineCommandValidator : AbstractValidator<UpdateAirlineCommand>
{
    public UpdateAirlineCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Düzgün aviaşirkət ID-si daxil edilməlidir.");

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
