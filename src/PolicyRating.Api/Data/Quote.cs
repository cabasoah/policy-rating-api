namespace PolicyRating.Api.Data;

public class Quote
{
    public Guid Id { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public required string VehicleType { get; set; }
    public int DriverAge { get; set; }
    public int ClaimsLastFiveYears { get; set; }
    public decimal Base { get; set; }
    public decimal AgeFactor { get; set; }
    public decimal ClaimsFactor { get; set; }
    public decimal Premium { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
