using AirlineReservation.Domain.Enums;
using FluentValidation;

namespace AirlineReservation.Application.Features.Reviews.Commands.ModerateReview;

public class ModerateReviewCommandValidator : AbstractValidator<ModerateReviewCommand>
{
    public const int MaxModeratorNotesLength = 500;

    public ModerateReviewCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Rəy ID-si müsbət olmalıdır.");
        RuleFor(x => x.Dto).NotNull().WithMessage("Moderasiya məlumatı tələb olunur.");

        When(x => x.Dto != null, () =>
        {
            // Moderation is a decision: approve or reject (Pending is the state before it)
            RuleFor(x => x.Dto.Status)
                .IsInEnum().WithMessage("Naməlum rəy statusu.")
                .Must(s => s is ReviewStatus.Approved or ReviewStatus.Rejected)
                .WithMessage("Rəy yalnız təsdiqlənə (Approved) və ya rədd edilə (Rejected) bilər.");

            // Same limit as the database column (ReviewConfiguration)
            RuleFor(x => x.Dto.ModeratorNotes)
                .MaximumLength(MaxModeratorNotesLength)
                .WithMessage($"Moderator qeydi {MaxModeratorNotesLength} simvoldan çox ola bilməz.");
        });
    }
}
