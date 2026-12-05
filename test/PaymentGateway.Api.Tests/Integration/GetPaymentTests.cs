using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Integration;

public class GetPaymentTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly int ExpiryYear = DateTime.UtcNow.Year + 1;

    private readonly HttpClient _client = factory.CreateClient();
    private readonly IPaymentsRepository _repository = factory.Services.GetRequiredService<IPaymentsRepository>();
    private readonly PendingPayment _pending = TestData.PendingPayment(TestData.CardPayment(
        cardNumber: CardNumber.Parse("2222405343248877"),
        expiry: CardExpiry.Create(4, ExpiryYear),
        amount: new Money(100, Currency.GBP)));

    [Fact]
    public async Task AuthorizedPayment_Returns200WithItsDetails()
    {
        await StoreAsync(_pending.Authorize(TestData.AuthorizationCode()));

        HttpResponseMessage response = await _client.GetAsync($"/api/payments/{_pending.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            {
              "id": "{{_pending.Id}}",
              "status": "Authorized",
              "cardNumberLastFour": "8877",
              "expiryMonth": 4,
              "expiryYear": {{ExpiryYear}},
              "currency": "GBP",
              "amount": 100
            }
            """);
    }

    [Fact]
    public async Task DeclinedPayment_Returns200WithItsDetails()
    {
        await StoreAsync(_pending.Decline());

        HttpResponseMessage response = await _client.GetAsync($"/api/payments/{_pending.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            {
              "id": "{{_pending.Id}}",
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
    public async Task PendingPayment_Returns503WithItsStatus()
    {
        await StoreAsync();

        HttpResponseMessage response = await _client.GetAsync($"/api/payments/{_pending.Id}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            { "id": "{{_pending.Id}}", "status": "Pending" }
            """);
    }

    [Fact]
    public async Task UnknownPayment_Returns503WithItsStatus()
    {
        await StoreAsync(_pending.MarkUnknown());

        HttpResponseMessage response = await _client.GetAsync($"/api/payments/{_pending.Id}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            { "id": "{{_pending.Id}}", "status": "Unknown" }
            """);
    }

    [Fact]
    public async Task MissingPayment_Returns404WithNotFoundStatus()
    {
        Guid id = Guid.NewGuid();

        HttpResponseMessage response = await _client.GetAsync($"/api/payments/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await RawJson.AssertBodyAsync(response, $$"""
            { "id": "{{id}}", "status": "NotFound" }
            """);
    }

    private async Task StoreAsync(Payment? next = null)
    {
        await _repository.AddAsync(_pending, CancellationToken.None);
        if (next is not null)
        {
            await _repository.UpdateAsync(_pending, next, CancellationToken.None);
        }
    }
}