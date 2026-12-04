using AirlineReservation.Domain.Entities;
using FluentValidation;

namespace AirlineReservation.Application.Features.Contact.Commands.CreateContactMessage;

public class CreateContactMessageCommandValidator : AbstractValidator<CreateContactMessageCommand>
{
    public const int NameMinLength = 2;
    public const int MessageMinLength = 10;

    public CreateContactMessageCommandValidator()
    {
        RuleFor(x => x.Dto).NotNull().WithMessage("Mesaj məlumatları göndərilməyib.");

        When(x => x.Dto != null, () =>
        {
            RuleFor(x => x.Dto.Name)
                .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Ad və soyad daxil edilməlidir.")
                .Must(v => v is null || v.Trim().Length >= NameMinLength)
                    .WithMessage($"Ad və soyad ən azı {NameMinLength} simvol olmalıdır.")
                .Must(v => v is null || v.Trim().Length <= ContactMessage.NameMaxLength)
                    .WithMessage($"Ad və soyad {ContactMessage.NameMaxLength} simvoldan çox ola bilməz.");

            RuleFor(x => x.Dto.Email)
                .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("E-poçt ünvanı daxil edilməlidir.")
                .Must(v => v is null || v.Trim().Length <= ContactMessage.EmailMaxLength)
                    .WithMessage($"E-poçt ünvanı {ContactMessage.EmailMaxLength} simvoldan çox ola bilməz.")
                .Must(BeValidEmail).WithMessage("E-poçt ünvanının formatı düzgün deyil.");

            RuleFor(x => x.Dto.Subject)
                .Must(ContactSubjects.IsValid)
                .WithMessage($"Mövzu yalnız bunlardan biri ola bilər: {string.Join(", ", ContactSubjects.All)}.");

            RuleFor(x => x.Dto.Message)
                .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Mesaj mətni daxil edilməlidir.")
                .Must(v => v is null || v.Trim().Length >= MessageMinLength)
                    .WithMessage($"Mesaj ən azı {MessageMinLength} simvol olmalıdır.")
                .Must(v => v is null || v.Trim().Length <= ContactMessage.MessageMaxLength)
                    .WithMessage($"Mesaj {ContactMessage.MessageMaxLength} simvoldan çox ola bilməz.");
        });
    }

    /// <summary>
    /// local@domain.tld: one "@", no spaces, a dot in the domain, no empty labels.
    /// Stricter than FluentValidation's EmailAddress(), which accepts "a@b".
    /// </summary>
    private static bool BeValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true; // reported by the "required" rule

        var email = value.Trim();
        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@') || email.Any(char.IsWhiteSpace)) return false;

        var domain = email[(at + 1)..];
        var labels = domain.Split('.');
        return labels.Length >= 2
               && labels.All(l => l.Length > 0 && !l.StartsWith('-') && !l.EndsWith('-'))
               && labels[^1].Length >= 2;
    }
}
