using FluentValidation;

namespace AirlineReservation.Application.Features.Bookings.Queries.GetAdminBookings;

public class GetAdminBookingsQueryValidator : AbstractValidator<GetAdminBookingsQuery>
{
    public GetAdminBookingsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Səhifə nömrəsi ən azı 1 olmalıdır.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .WithMessage("Səhifə ölçüsü 1 ilə 100 arasında olmalıdır.");

        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage("Başlanğıc tarixi bitmə tarixindən böyük ola bilməz.");
    }
}
