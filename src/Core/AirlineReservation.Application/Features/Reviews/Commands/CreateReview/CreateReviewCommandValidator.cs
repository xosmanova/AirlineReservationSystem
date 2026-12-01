using FluentValidation;

namespace AirlineReservation.Application.Features.Reviews.Commands.CreateReview;

public class CreateReviewCommandValidator : AbstractValidator<CreateReviewCommand>
{
    public CreateReviewCommandValidator()
    {
        RuleFor(x => x.Dto).NotNull().WithMessage("Review data is required.");

        When(x => x.Dto != null, () =>
        {
            RuleFor(x => x.Dto.PassengerName)
                .NotEmpty().WithMessage("Sərnişin adı daxil edilməlidir.")
                .MaximumLength(100).WithMessage("Sərnişin adı 100 simvoldan çox ola bilməz.");

            RuleFor(x => x.Dto.Rating)
                .InclusiveBetween(1, 5).WithMessage("Qiymətləndirmə 1 və 5 ulduz arasında olmalıdır.");

            RuleFor(x => x.Dto.Comment)
                .NotEmpty().WithMessage("Rəy mətni daxil edilməlidir.")
                .MinimumLength(5).WithMessage("Rəy mətni ən azı 5 simvol olmalıdır.")
                .MaximumLength(1000).WithMessage("Rəy mətni 1000 simvoldan çox ola bilməz.");
        });
    }
}
