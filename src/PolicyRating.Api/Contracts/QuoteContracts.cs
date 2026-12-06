using System.ComponentModel.DataAnnotations;
using PolicyRating.Api.Data;

namespace PolicyRating.Api.Contracts;

// Nullable ints so a missing field fails [Required] instead of silently binding to 0.
// Properties rather than positional parameters so errors are keyed by JSON name.
public sealed record QuoteRequest
{
    [Required]
    public string? VehicleType { get; init; }

    [Required, Range(16, 100)]
    public int? DriverAge { get; init; }

    [Required, Range(0, int.MaxValue, ErrorMessage = "claimsLastFiveYears must not be negative.")]
    public int? ClaimsLastFiveYears { get; init; }
}

public sealed record BreakdownResponse(decimal Base, decimal AgeFactor, decimal ClaimsFactor);

public sealed record QuoteResponse(Guid QuoteId, decimal Premium, BreakdownResponse Breakdown, DateTimeOffset CreatedAt)
{
    public static QuoteResponse From(Quote quote) => new(
        quote.Id,
        AtLeastTwoPlaces(quote.Premium),
        new BreakdownResponse(
            AtLeastTwoPlaces(quote.Base),
            AtLeastTwoPlaces(quote.AgeFactor),
            AtLeastTwoPlaces(quote.ClaimsFactor)),
        quote.CreatedAt);

    // SQLite round-trips 1575.00 as 1575.0. Adding 0.00m restores a scale of at least
    // two decimal places without changing the value, so JSON always shows e.g. 1575.00.
    private static decimal AtLeastTwoPlaces(decimal value) => value + 0.00m;
}
