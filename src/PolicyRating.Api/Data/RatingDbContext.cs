using Microsoft.EntityFrameworkCore;

namespace PolicyRating.Api.Data;

public class RatingDbContext(DbContextOptions<RatingDbContext> options) : DbContext(options)
{
    public DbSet<VehicleRate> VehicleRates => Set<VehicleRate>();
    public DbSet<Quote> Quotes => Set<Quote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VehicleRate>(rate =>
        {
            rate.HasKey(r => r.VehicleType);
            rate.Property(r => r.VehicleType).HasMaxLength(20).UseCollation("NOCASE");
            rate.HasData(
                new VehicleRate { VehicleType = "Sedan", BaseAnnualPremium = 900.00m },
                new VehicleRate { VehicleType = "SUV", BaseAnnualPremium = 1100.00m },
                new VehicleRate { VehicleType = "Truck", BaseAnnualPremium = 1300.00m });
        });

        modelBuilder.Entity<Quote>(quote =>
        {
            quote.HasKey(q => q.Id);
            quote.HasIndex(q => q.IdempotencyKey).IsUnique();
            quote.Property(q => q.VehicleType).HasMaxLength(20);
        });
    }
}
