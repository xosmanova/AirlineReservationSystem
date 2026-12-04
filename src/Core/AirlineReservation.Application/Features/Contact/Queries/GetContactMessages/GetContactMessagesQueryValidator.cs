using FluentValidation;

namespace AirlineReservation.Application.Features.Contact.Queries.GetContactMessages;

public class GetContactMessagesQueryValidator : AbstractValidator<GetContactMessagesQuery>
{
    public const int MaxPageSize = 100;

    public GetContactMessagesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Səhifə nömrəsi 1-dən kiçik ola bilməz.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize)
            .WithMessage($"Səhifə ölçüsü 1 ilə {MaxPageSize} arasında olmalıdır.");
    }
}
