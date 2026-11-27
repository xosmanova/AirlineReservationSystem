using FluentValidation;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.CreateAircraft;

public class CreateAircraftCommandValidator : AbstractValidator<CreateAircraftCommand>
{
    public CreateAircraftCommandValidator()
    {
        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Təyyarə modeli mütləqdir.")
            .MinimumLength(2).WithMessage("Model adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(100).WithMessage("Model adı 100 simvoldan çox ola bilməz.");

        RuleFor(x => x.TailNumber)
            .NotEmpty().WithMessage("Quyruq / Qeydiyyat nömrəsi mütləqdir.")
            .MinimumLength(3).WithMessage("Quyruq nömrəsi ən azı 3 simvol olmalıdır.")
            .MaximumLength(20).WithMessage("Quyruq nömrəsi 20 simvoldan çox ola bilməz.");

        RuleFor(x => x.AirlineId)
            .GreaterThan(0).WithMessage("Düzgün aviaşirkət seçilməlidir.");

        RuleFor(x => x.TotalRows)
            .InclusiveBetween(10, 60).WithMessage("Sıra sayı 10 ilə 60 arasında olmalıdır.");
    }
}
