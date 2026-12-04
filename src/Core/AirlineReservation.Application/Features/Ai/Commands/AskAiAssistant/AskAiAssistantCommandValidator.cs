using FluentValidation;

namespace AirlineReservation.Application.Features.Ai.Commands.AskAiAssistant;

/// <summary>
/// Bounds the anonymous assistant input: every question triggers database lookups, and without a limit
/// a single request could carry megabytes of text. The client input allows 300 characters.
/// </summary>
public class AskAiAssistantCommandValidator : AbstractValidator<AskAiAssistantCommand>
{
    public const int MaxMessageLength = 500;

    private static readonly string[] SupportedLanguages = ["az", "en"];

    public AskAiAssistantCommandValidator()
    {
        RuleFor(x => x.Message)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Sual boş ola bilməz.")
            .Must(m => !string.IsNullOrWhiteSpace(m)).WithMessage("Sual boş ola bilməz.")
            .MaximumLength(MaxMessageLength).WithMessage($"Sual ən çox {MaxMessageLength} simvol ola bilər.");

        // Omitted language means "az" (the command default); anything else must be a supported one
        RuleFor(x => x.Language)
            .Must(l => l is null || SupportedLanguages.Contains(l.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Dil 'az' və ya 'en' olmalıdır.");
    }
}
