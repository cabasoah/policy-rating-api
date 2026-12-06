using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PolicyRating.Api.Data;

namespace PolicyRating.Tests.Integration;

public class IdempotencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Same_key_and_same_body_returns_original_quote_with_200()
    {
        var key = Guid.NewGuid().ToString();
        var body = QuoteApi.Body("SUV", 22, 1);

        var first = await _client.PostQuote(body, key);
        var second = await _client.PostQuote(body, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var original = await first.Content.ReadFromJsonAsync<QuoteDto>();
        var replayed = await second.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.Equal(original, replayed);
        Assert.Equal(1, CountQuotes(original!.QuoteId));
    }

    [Fact]
    public async Task Same_key_with_different_body_returns_409_problem()
    {
        var key = Guid.NewGuid().ToString();

        var first = await _client.PostQuote(QuoteApi.Body("Sedan", 30, 0), key);
        var second = await _client.PostQuote(QuoteApi.Body("Sedan", 30, 1), key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        await CreateQuoteTests.AssertProblem(second, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Different_keys_with_same_body_create_separate_quotes()
    {
        var body = QuoteApi.Body("Truck", 40, 0);

        var first = await _client.PostQuote(body, Guid.NewGuid().ToString());
        var second = await _client.PostQuote(body, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var a = await first.Content.ReadFromJsonAsync<QuoteDto>();
        var b = await second.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.NotEqual(a!.QuoteId, b!.QuoteId);
    }

    private int CountQuotes(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RatingDbContext>();
        return db.Quotes.Count(q => q.Id == id);
    }
}
