using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PolicyRating.Tests.Integration;

public class CreateQuoteTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Valid_request_returns_201_with_quote()
    {
        var response = await _client.PostQuote(QuoteApi.Body("Sedan", 24, 1));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        // Check the wire format, not just what deserializes.
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        var quoteId = root.GetProperty("quoteId").GetGuid();
        Assert.NotEqual(Guid.Empty, quoteId);
        Assert.Equal(1575.00m, root.GetProperty("premium").GetDecimal());
        var breakdown = root.GetProperty("breakdown");
        Assert.Equal(900.00m, breakdown.GetProperty("base").GetDecimal());
        Assert.Equal(1.40m, breakdown.GetProperty("ageFactor").GetDecimal());
        Assert.Equal(1.25m, breakdown.GetProperty("claimsFactor").GetDecimal());
        var createdAt = root.GetProperty("createdAt").GetDateTimeOffset();
        Assert.True((DateTimeOffset.UtcNow - createdAt).Duration() < TimeSpan.FromMinutes(1));

        Assert.Equal($"/api/quotes/{quoteId}", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("Sedan", 900.00)]
    [InlineData("SUV", 1100.00)]
    [InlineData("Truck", 1300.00)]
    public async Task Seeded_rate_table_supplies_base_premium(string vehicleType, decimal expectedBase)
    {
        var response = await _client.PostQuote(QuoteApi.Body(vehicleType, 30, 0));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.Equal(expectedBase, quote!.Breakdown.Base);
        Assert.Equal(expectedBase, quote.Premium);
    }

    [Fact]
    public async Task Vehicle_type_is_case_insensitive()
    {
        var response = await _client.PostQuote(QuoteApi.Body("suv", 30, 0));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.Equal(1100.00m, quote!.Breakdown.Base);
    }

    [Fact]
    public async Task Unknown_vehicle_type_returns_400_problem()
    {
        var response = await _client.PostQuote(QuoteApi.Body("Motorbike", 30, 0));

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("vehicleType", out _), "errors should mention vehicleType");
    }

    [Theory]
    [InlineData(15)]
    [InlineData(101)]
    public async Task Driver_age_out_of_range_returns_400_problem(int age)
    {
        var response = await _client.PostQuote(QuoteApi.Body("Sedan", age, 0));

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("driverAge", out _), "errors should mention driverAge");
    }

    [Theory]
    [InlineData(16)]
    [InlineData(100)]
    public async Task Driver_age_at_limits_is_accepted(int age)
    {
        var response = await _client.PostQuote(QuoteApi.Body("Sedan", age, 0));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Negative_claims_returns_400_problem()
    {
        var response = await _client.PostQuote(QuoteApi.Body("Sedan", 30, -1));

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("claimsLastFiveYears", out _), "errors should mention claimsLastFiveYears");
    }

    [Fact]
    public async Task Missing_fields_return_400_problem()
    {
        var response = await _client.PostQuote(new { });

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("vehicleType", out _));
        Assert.True(errors.TryGetProperty("driverAge", out _));
        Assert.True(errors.TryGetProperty("claimsLastFiveYears", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Missing_idempotency_key_returns_400_problem(string? key)
    {
        var response = await _client.PostQuote(QuoteApi.Body(), key!);

        await AssertProblem(response, HttpStatusCode.BadRequest);
    }

    private static async Task<JsonElement> AssertValidationProblem(HttpResponseMessage response)
    {
        var root = await AssertProblem(response, HttpStatusCode.BadRequest);
        return root.GetProperty("errors");
    }

    internal static async Task<JsonElement> AssertProblem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement.Clone();
        Assert.Equal((int)status, root.GetProperty("status").GetInt32());
        return root;
    }
}
