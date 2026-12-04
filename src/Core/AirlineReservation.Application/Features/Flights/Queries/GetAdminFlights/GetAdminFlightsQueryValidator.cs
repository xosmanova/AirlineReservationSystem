using FluentValidation;

namespace AirlineReservation.Application.Features.Flights.Queries.GetAdminFlights;

public sealed class GetAdminFlightsQueryValidator : AbstractValidator<GetAdminFlightsQuery>
{
    public const int MaxPageSize = 100;

    public GetAdminFlightsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Səhifə nömrəsi 1 və ya daha böyük olmalıdır.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage($"Səhifə ölçüsü 1 ilə {MaxPageSize} arasında olmalıdır.");
        RuleFor(x => x.Search).MaximumLength(100).WithMessage("Axtarış mətni ən çox 100 simvol ola bilər.");
        RuleFor(x => x.Origin).MaximumLength(3).WithMessage("Hava limanı kodu ən çox 3 simvol ola bilər.");
        RuleFor(x => x.Destination).MaximumLength(3).WithMessage("Hava limanı kodu ən çox 3 simvol ola bilər.");
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue).WithMessage("Naməlum reys statusu.");
    }
}
