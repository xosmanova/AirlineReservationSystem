using FluentValidation;

namespace AirlineReservation.Application.Features.Flights.Queries.GetRouteStartingPrices;

public class GetRouteStartingPricesQueryValidator : AbstractValidator<GetRouteStartingPricesQuery>
{
    public GetRouteStartingPricesQueryValidator()
    {
        RuleFor(x => x.From)
            .NotEmpty()
            .WithMessage("Departure airport code is required.")
            .Matches("^[A-Za-z]{3}$")
            .WithMessage("Departure airport code must be a 3-letter IATA code.");

        RuleFor(x => x.ArrivalCodes)
            .NotEmpty()
            .WithMessage("At least one arrival airport code is required.")
            .Must(codes => codes.Count <= GetRouteStartingPricesQuery.MaxDestinations)
            .WithMessage($"At most {GetRouteStartingPricesQuery.MaxDestinations} arrival airport codes are allowed.");

        RuleForEach(x => x.ArrivalCodes)
            .Matches("^[A-Z]{3}$")
            .WithMessage("Arrival airport codes must be 3-letter IATA codes.");
    }
}
