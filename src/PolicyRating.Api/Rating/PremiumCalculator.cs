namespace PolicyRating.Api.Rating;

public sealed record PremiumResult(decimal Premium, decimal Base, decimal AgeFactor, decimal ClaimsFactor);

public static class PremiumCalculator
{
    public static PremiumResult Calculate(decimal basePremium, int driverAge, int claimsLastFiveYears)
    {
        var ageFactor = AgeFactor(driverAge);
        var claimsFactor = ClaimsFactor(claimsLastFiveYears);
        // Round once, at the end, so intermediate products keep full precision.
        var premium = Math.Round(basePremium * ageFactor * claimsFactor, 2, MidpointRounding.AwayFromZero);
        return new PremiumResult(premium, basePremium, ageFactor, claimsFactor);
    }

    public static decimal AgeFactor(int driverAge) => driverAge switch
    {
        < 25 => 1.40m,
        < 65 => 1.00m,
        _ => 1.15m,
    };

    public static decimal ClaimsFactor(int claimsLastFiveYears) => claimsLastFiveYears switch
    {
        0 => 1.00m,
        1 => 1.25m,
        _ => 1.60m,
    };
}
