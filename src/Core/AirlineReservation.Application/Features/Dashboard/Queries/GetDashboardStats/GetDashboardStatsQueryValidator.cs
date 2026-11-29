using FluentValidation;

namespace AirlineReservation.Application.Features.Dashboard.Queries.GetDashboardStats;

public class GetDashboardStatsQueryValidator : AbstractValidator<GetDashboardStatsQuery>
{
    public GetDashboardStatsQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => !x.FromDate.HasValue || !x.ToDate.HasValue || x.FromDate.Value <= x.ToDate.Value)
            .WithMessage("Başlanğıc tarixi bitmə tarixindən böyük ola bilməz.");
    }
}
