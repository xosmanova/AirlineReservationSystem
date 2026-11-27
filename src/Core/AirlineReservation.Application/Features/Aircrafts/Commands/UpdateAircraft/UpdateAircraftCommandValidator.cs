using FluentValidation;

namespace AirlineReservation.Application.Features.Aircrafts.Commands.UpdateAircraft;

public class UpdateAircraftCommandValidator : AbstractValidator<UpdateAircraftCommand>
{
    public UpdateAircraftCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Düzgün təyyarə ID-si tələb olunur.");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Təyyarə modeli mütləqdir.")
            .MinimumLength(2).WithMessage("Model adı ən azı 2 simvol olmalıdır.")
            .MaximumLength(100).WithMessage("Model adı 100 simvoldan çox ola bilməz.");

        RuleFor(x => x.TailNumber)
            .NotEmpty().WithMessage("Quyruq nömrəsi mütləqdir.")
            .MinimumLength(3).WithMessage("Quyruq nömrəsi ən azı 3 simvol olmalıdır.")
            .MaximumLength(20).WithMessage("Quyruq nömrəsi 20 simvoldan çox ola bilməz.");

        RuleFor(x => x.AirlineId)
            .GreaterThan(0).WithMessage("Düzgün aviaşirkət seçilməlidir.");
    }
}
