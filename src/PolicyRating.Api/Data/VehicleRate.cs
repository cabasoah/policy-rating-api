namespace PolicyRating.Api.Data;

public class VehicleRate
{
    public required string VehicleType { get; set; }
    public decimal BaseAnnualPremium { get; set; }
}
