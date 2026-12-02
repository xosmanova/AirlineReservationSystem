namespace AirlineReservation.Application.Common.Constants;

/// <summary>
/// Single source of truth for optional ancillary baggage and meal pricing fees across checkout and reporting.
/// </summary>
public static class AncillaryPricing
{
    public const string StandardOption = "Standard";
    public const string Heavy20BaggageOption = "Heavy20";
    public const string Heavy32BaggageOption = "Heavy32";
    public const string BreakfastMealOption = "Breakfast";
    public const string VegetarianMealOption = "Vegetarian";
    public const string HalalMealOption = "Halal";

    public const decimal Heavy20BaggageFee = 25.00m;
    public const decimal Heavy32BaggageFee = 45.00m;

    public const decimal BreakfastMealFee = 15.00m;
    public const decimal VegetarianMealFee = 18.00m;
    public const decimal HalalMealFee = 15.00m;

    public static readonly string[] OrderedMealOptions =
    [
        StandardOption,
        BreakfastMealOption,
        VegetarianMealOption,
        HalalMealOption
    ];

    public static readonly string[] OrderedBaggageOptions =
    [
        StandardOption,
        Heavy20BaggageOption,
        Heavy32BaggageOption
    ];

    public static decimal GetBaggageFee(string? baggageOption)
    {
        if (string.Equals(baggageOption, Heavy20BaggageOption, StringComparison.OrdinalIgnoreCase))
        {
            return Heavy20BaggageFee;
        }

        if (string.Equals(baggageOption, Heavy32BaggageOption, StringComparison.OrdinalIgnoreCase))
        {
            return Heavy32BaggageFee;
        }

        return 0m;
    }

    public static decimal GetMealFee(string? mealOption)
    {
        if (string.Equals(mealOption, BreakfastMealOption, StringComparison.OrdinalIgnoreCase))
        {
            return BreakfastMealFee;
        }

        if (string.Equals(mealOption, VegetarianMealOption, StringComparison.OrdinalIgnoreCase))
        {
            return VegetarianMealFee;
        }

        if (string.Equals(mealOption, HalalMealOption, StringComparison.OrdinalIgnoreCase))
        {
            return HalalMealFee;
        }

        return 0m;
    }

    public static decimal CalculateAncillaryFee(string? baggageOption, string? mealOption) =>
        GetBaggageFee(baggageOption) + GetMealFee(mealOption);
}
