using PolicyRating.Api.Rating;

namespace PolicyRating.Tests.Unit;

public class PremiumCalculatorTests
{
    public static TheoryData<int, decimal> AgeCases => new()
    {
        { 16, 1.40m },
        { 24, 1.40m },
        { 25, 1.00m },
        { 64, 1.00m },
        { 65, 1.15m },
        { 100, 1.15m },
    };

    [Theory]
    [MemberData(nameof(AgeCases))]
    public void AgeFactor_follows_age_bands(int age, decimal expected)
    {
        Assert.Equal(expected, PremiumCalculator.AgeFactor(age));
    }

    public static TheoryData<int, decimal> ClaimsCases => new()
    {
        { 0, 1.00m },
        { 1, 1.25m },
        { 2, 1.60m },
        { 5, 1.60m },
    };

    [Theory]
    [MemberData(nameof(ClaimsCases))]
    public void ClaimsFactor_follows_claim_bands(int claims, decimal expected)
    {
        Assert.Equal(expected, PremiumCalculator.ClaimsFactor(claims));
    }

    public static TheoryData<decimal, int, int, decimal> PremiumCases => new()
    {
        { 900.00m, 24, 1, 1575.00m },   // Sedan, young driver, one claim
        { 1100.00m, 65, 2, 2024.00m },  // SUV, senior driver, two claims
        { 1300.00m, 30, 0, 1300.00m },  // Truck, standard driver, no claims
        { 1300.00m, 70, 1, 1868.75m },  // Truck, senior driver, one claim
    };

    [Theory]
    [MemberData(nameof(PremiumCases))]
    public void Calculate_multiplies_base_by_both_factors(decimal basePremium, int age, int claims, decimal expected)
    {
        Assert.Equal(expected, PremiumCalculator.Calculate(basePremium, age, claims).Premium);
    }

    [Fact]
    public void Calculate_rounds_to_two_decimal_places()
    {
        // 10.01 x 1.15 x 1.25 = 14.389375
        Assert.Equal(14.39m, PremiumCalculator.Calculate(10.01m, 70, 1).Premium);
    }

    [Fact]
    public void Calculate_rounds_midpoint_away_from_zero()
    {
        // 100.02 x 1.00 x 1.25 = 125.025; banker's rounding would give 125.02
        Assert.Equal(125.03m, PremiumCalculator.Calculate(100.02m, 30, 1).Premium);
    }

    [Fact]
    public void Calculate_returns_breakdown()
    {
        var result = PremiumCalculator.Calculate(900.00m, 24, 2);

        Assert.Equal(900.00m, result.Base);
        Assert.Equal(1.40m, result.AgeFactor);
        Assert.Equal(1.60m, result.ClaimsFactor);
        Assert.Equal(2016.00m, result.Premium);
    }
}
