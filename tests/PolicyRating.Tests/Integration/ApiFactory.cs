using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace PolicyRating.Tests.Integration;

/// <summary>Runs the real API against a throwaway SQLite file per test class.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"rating-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Rating", $"Data Source={_dbPath}");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        // Pooled connections keep the file locked on Windows.
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}

public static class QuoteApi
{
    public static object Body(string vehicleType = "Sedan", int driverAge = 30, int claims = 0) =>
        new { vehicleType, driverAge, claimsLastFiveYears = claims };

    public static Task<HttpResponseMessage> PostQuote(this HttpClient client, object body, string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/quotes") { Content = JsonContent.Create(body) };
        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> PostQuote(this HttpClient client, object body) =>
        client.PostQuote(body, Guid.NewGuid().ToString());
}

public sealed record BreakdownDto(decimal Base, decimal AgeFactor, decimal ClaimsFactor);

public sealed record QuoteDto(Guid QuoteId, decimal Premium, BreakdownDto Breakdown, DateTimeOffset CreatedAt);
