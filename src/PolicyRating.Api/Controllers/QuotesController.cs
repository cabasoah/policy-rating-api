using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolicyRating.Api.Contracts;
using PolicyRating.Api.Data;
using PolicyRating.Api.Rating;

namespace PolicyRating.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public class QuotesController(RatingDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        QuoteRequest request,
        [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        CancellationToken ct)
    {
        // VehicleType uses a NOCASE collation, so this match ignores case.
        var rate = await db.VehicleRates.AsNoTracking()
            .SingleOrDefaultAsync(r => r.VehicleType == request.VehicleType, ct);
        if (rate is null)
        {
            ModelState.AddModelError("vehicleType", $"Unknown vehicle type '{request.VehicleType}'.");
            return ValidationProblem(ModelState);
        }

        var driverAge = request.DriverAge!.Value;
        var claims = request.ClaimsLastFiveYears!.Value;
        var requestHash = HashRequest(rate.VehicleType, driverAge, claims);

        var existing = await FindByKey(idempotencyKey, ct);
        if (existing is not null)
        {
            return Replay(existing, requestHash);
        }

        var result = PremiumCalculator.Calculate(rate.BaseAnnualPremium, driverAge, claims);
        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            VehicleType = rate.VehicleType,
            DriverAge = driverAge,
            ClaimsLastFiveYears = claims,
            Base = result.Base,
            AgeFactor = result.AgeFactor,
            ClaimsFactor = result.ClaimsFactor,
            Premium = result.Premium,
            CreatedAt = clock.GetUtcNow(),
        };
        db.Quotes.Add(quote);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A concurrent request with the same key won the insert; treat this one as a replay.
            db.ChangeTracker.Clear();
            existing = await FindByKey(idempotencyKey, ct);
            if (existing is null)
            {
                throw;
            }
            return Replay(existing, requestHash);
        }

        return Created($"/api/quotes/{quote.Id}", QuoteResponse.From(quote));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var quote = await db.Quotes.AsNoTracking().SingleOrDefaultAsync(q => q.Id == id, ct);
        return quote is null ? NotFound() : Ok(QuoteResponse.From(quote));
    }

    private Task<Quote?> FindByKey(string idempotencyKey, CancellationToken ct) =>
        db.Quotes.AsNoTracking().SingleOrDefaultAsync(q => q.IdempotencyKey == idempotencyKey, ct);

    private IActionResult Replay(Quote existing, string requestHash) =>
        existing.RequestHash == requestHash
            ? Ok(QuoteResponse.From(existing))
            : Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Idempotency key conflict",
                detail: "This Idempotency-Key was already used with a different request body.");

    // Hash the normalised values, not the raw JSON, so formatting or key order
    // differences (or "suv" vs "SUV") still count as the same request.
    private static string HashRequest(string vehicleType, int driverAge, int claims) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{vehicleType}|{driverAge}|{claims}")));
}
