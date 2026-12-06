using System.Net;
using System.Net.Http.Json;

namespace PolicyRating.Tests.Integration;

public class GetQuoteTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Existing_quote_returns_200_with_saved_quote()
    {
        var created = await (await _client.PostQuote(QuoteApi.Body("Truck", 70, 1)))
            .Content.ReadFromJsonAsync<QuoteDto>();

        var response = await _client.GetAsync($"/api/quotes/{created!.QuoteId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await response.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.Equal(created, fetched);
        Assert.Equal(1868.75m, fetched!.Premium);
    }

    [Fact]
    public async Task Amounts_and_factors_are_serialized_with_two_decimal_places()
    {
        // SQLite stores decimals as text without trailing zeros; the API must still emit 1575.00, not 1575.0.
        var post = await _client.PostQuote(QuoteApi.Body("Sedan", 24, 1));
        var postJson = await post.Content.ReadAsStringAsync();
        var id = (await post.Content.ReadFromJsonAsync<QuoteDto>())!.QuoteId;
        var getJson = await _client.GetStringAsync($"/api/quotes/{id}");

        foreach (var json in new[] { postJson, getJson })
        {
            Assert.Contains("\"premium\":1575.00", json);
            Assert.Contains("\"base\":900.00", json);
            Assert.Contains("\"ageFactor\":1.40", json);
            Assert.Contains("\"claimsFactor\":1.25", json);
        }
    }

    [Fact]
    public async Task Unknown_id_returns_404_problem()
    {
        var response = await _client.GetAsync($"/api/quotes/{Guid.NewGuid()}");

        await CreateQuoteTests.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Non_guid_id_returns_404()
    {
        var response = await _client.GetAsync("/api/quotes/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
