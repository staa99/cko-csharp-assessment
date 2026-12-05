using System.Net;
using System.Text.Json.Nodes;

using PaymentGateway.Api.Tests.Integration;

namespace PaymentGateway.Api.Tests.EndToEnd;

[Trait("Category", "E2E")]
public class BankSimulatorTests(BankSimulatorFixture simulator) : IClassFixture<BankSimulatorFixture>
{
    private static readonly int ExpiryYear = DateTime.UtcNow.Year + 1;

    private readonly HttpClient _client = simulator.CreateClient();

    [Fact]
    public async Task ACardEndingInAnOddDigit_IsAuthorized()
    {
        HttpResponseMessage response = await _client.PostAsync("/api/payments", RawJson.Content(Request("2222405343248877")));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        string id = await ReadIdAsync(response);
        string expected = $$"""
            {
              "id": "{{id}}",
              "status": "Authorized",
              "cardNumberLastFour": "8877",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 100
            }
            """;
        await RawJson.AssertBodyAsync(response, expected);

        HttpResponseMessage stored = await _client.GetAsync($"/api/payments/{id}");
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        await RawJson.AssertBodyAsync(stored, expected);
    }

    [Fact]
    public async Task ACardEndingInAnEvenDigit_IsDeclined()
    {
        HttpResponseMessage response = await _client.PostAsync("/api/payments", RawJson.Content(Request("2222405343248878")));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            {
              "id": "{{await ReadIdAsync(response)}}",
              "status": "Declined",
              "cardNumberLastFour": "8878",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 100
            }
            """);
    }

    [Fact]
    public async Task ACardEndingInZero_LeavesThePaymentUnknown()
    {
        HttpResponseMessage response = await _client.PostAsync("/api/payments", RawJson.Content(Request("2222405343248870")));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        string id = await ReadIdAsync(response);
        string expected = $$"""
            { "id": "{{id}}", "status": "Unknown" }
            """;
        await RawJson.AssertBodyAsync(response, expected);

        HttpResponseMessage stored = await _client.GetAsync($"/api/payments/{id}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, stored.StatusCode);
        await RawJson.AssertBodyAsync(stored, expected);
    }

    private static string Request(string cardNumber)
    {
        return $$"""
            {
              "cardNumber": "{{cardNumber}}",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 100,
              "cvv": "123"
            }
            """;
    }

    private static async Task<string> ReadIdAsync(HttpResponseMessage response)
    {
        return (string)JsonNode.Parse(await response.Content.ReadAsStringAsync())!["id"]!;
    }
}