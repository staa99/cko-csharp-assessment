using System.Net;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Infrastructure.Bank;

namespace PaymentGateway.Api.Tests.Integration;

public class PostPaymentTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly int ExpiryYear = DateTime.UtcNow.Year + 1;

    private static readonly string ValidRequest = $$"""
        {
          "cardNumber": "2222405343248877",
          "expiryMonth": 4,
          "expiryYear": {{ExpiryYear}},
          "currency": "GBP",
          "amount": 100,
          "cvv": "123"
        }
        """;

    [Fact]
    public async Task AnAuthorizedPayment_Returns201WithItsDetails()
    {
        HttpClient client = CreateClient(StubHttpMessageHandler.Returning(HttpStatusCode.OK, $$"""
            { "authorized": true, "authorization_code": "{{Guid.NewGuid()}}" }
            """));

        HttpResponseMessage response = await client.PostAsync("/api/payments", RawJson.Content(ValidRequest));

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

        HttpResponseMessage stored = await client.GetAsync($"/api/payments/{id}");
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        await RawJson.AssertBodyAsync(stored, expected);
    }

    [Fact]
    public async Task ADeclinedPayment_Returns201WithDeclinedStatus()
    {
        HttpClient client = CreateClient(StubHttpMessageHandler.Returning(HttpStatusCode.OK, """
            { "authorized": false, "authorization_code": "" }
            """));

        HttpResponseMessage response = await client.PostAsync("/api/payments", RawJson.Content(ValidRequest));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            {
              "id": "{{await ReadIdAsync(response)}}",
              "status": "Declined",
              "cardNumberLastFour": "8877",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 100
            }
            """);
    }

    [Fact]
    public async Task WhenTheBankIsUnavailable_Returns502AndThePaymentIsStoredAsUnknown()
    {
        HttpClient client = CreateClient(StubHttpMessageHandler.Returning(HttpStatusCode.ServiceUnavailable, "{}"));

        HttpResponseMessage response = await client.PostAsync("/api/payments", RawJson.Content(ValidRequest));

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        string id = await ReadIdAsync(response);
        string expected = $$"""
            { "id": "{{id}}", "status": "Unknown" }
            """;
        await RawJson.AssertBodyAsync(response, expected);

        HttpResponseMessage stored = await client.GetAsync($"/api/payments/{id}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, stored.StatusCode);
        await RawJson.AssertBodyAsync(stored, expected);
    }

    [Fact]
    public async Task AnInvalidRequest_Returns422RejectedWithoutCallingTheBank()
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(HttpStatusCode.OK, "{}");

        HttpResponseMessage response = await CreateClient(bank).PostAsync("/api/payments", RawJson.Content($$"""
            {
              "cardNumber": "1234",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 0,
              "cvv": "123"
            }
            """));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await RawJson.AssertBodyAsync(response, """
            {
              "status": "Rejected",
              "errors": ["Card number must be 14-19 digits.", "Amount must be greater than 0."]
            }
            """);
        Assert.Null(bank.LastRequest);
    }

    [Theory]
    [InlineData("", "The request body must be a JSON object.")]
    [InlineData("not json", "The request body must be a JSON object.")]
    [InlineData("null", "The request body must be a JSON object.")]
    [InlineData("[]", "The request body must be a JSON object.")]
    [InlineData("""{ "amount": "100" }""", "Amount must be a whole number.")]
    [InlineData("""{ "amount": 10.5 }""", "Amount must be a whole number.")]
    [InlineData("""{ "cardNumber": 2222405343248877 }""", "Card number must be a string.")]
    public async Task AMalformedBody_Returns422RejectedWithoutCallingTheBank(string body, string expectedError)
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(HttpStatusCode.OK, "{}");

        HttpResponseMessage response = await CreateClient(bank).PostAsync("/api/payments", RawJson.Content(body));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            {
              "status": "Rejected",
              "errors": ["{{expectedError}}"]
            }
            """);
        Assert.Null(bank.LastRequest);
    }

    private HttpClient CreateClient(StubHttpMessageHandler bank)
    {
        return factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddHttpClient<IAcquiringBank, AcquiringBankClient>().ConfigurePrimaryHttpMessageHandler(() => bank)))
            .CreateClient();
    }

    private static async Task<string> ReadIdAsync(HttpResponseMessage response)
    {
        return (string)JsonNode.Parse(await response.Content.ReadAsStringAsync())!["id"]!;
    }
}