using System.Net;
using System.Text.Json;

using Microsoft.Extensions.Logging.Abstractions;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Infrastructure.Bank;

namespace PaymentGateway.Api.Tests.Unit.Infrastructure;

public class AcquiringBankClientTests
{
    [Fact]
    public async Task SendsThePaymentInTheBanksFormat()
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(HttpStatusCode.OK, """{"authorized":false,"authorization_code":""}""");
        CardPayment card = TestData.CardPayment(expiry: CardExpiry.Create(4, DateTime.UtcNow.Year + 1));

        await CreateClient(bank).AuthorizeAsync(card, CancellationToken.None);

        Assert.Equal(HttpMethod.Post, bank.LastRequest?.Method);
        Assert.Equal(new Uri("http://bank.test/payments"), bank.LastRequest?.RequestUri);
        JsonElement body = JsonDocument.Parse(bank.LastRequestBody!).RootElement;
        Assert.Equal(card.CardNumber.Reveal(), body.GetProperty("card_number").GetString());
        Assert.Equal($"04/{card.Expiry.Year}", body.GetProperty("expiry_date").GetString());
        Assert.Equal(card.Amount.Currency.Code, body.GetProperty("currency").GetString());
        Assert.Equal(card.Amount.MinorUnits, body.GetProperty("amount").GetInt64());
        Assert.Equal(card.Cvv.Reveal(), body.GetProperty("cvv").GetString());
    }

    [Fact]
    public async Task AnAuthorizedResponse_ReturnsTheAuthorizationCode()
    {
        AuthorizationCode code = TestData.AuthorizationCode();
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(
            HttpStatusCode.OK, $$"""{"authorized":true,"authorization_code":"{{code}}"}""");

        BankAuthorizationResult result = await CreateClient(bank).AuthorizeAsync(TestData.CardPayment(), CancellationToken.None);

        Assert.Equal(new BankAuthorizationResult.Authorized(code), result);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, """{"authorized":false,"authorization_code":""}""")]
    [InlineData(HttpStatusCode.BadRequest, """{"error_message":"Not all required properties were sent in the request"}""")]
    public async Task ADeclinedOrRefusedPayment_ReturnsDeclined(HttpStatusCode statusCode, string body)
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(statusCode, body);

        BankAuthorizationResult result = await CreateClient(bank).AuthorizeAsync(TestData.CardPayment(), CancellationToken.None);

        Assert.IsType<BankAuthorizationResult.Declined>(result);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    [InlineData(HttpStatusCode.OK, """{"authorized":true,"authorization_code":""}""")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task AnUnusableResponse_MeansTheBankIsUnavailable(HttpStatusCode statusCode, string body)
    {
        StubHttpMessageHandler bank = StubHttpMessageHandler.Returning(statusCode, body);

        await Assert.ThrowsAsync<BankUnavailableException>(
            () => CreateClient(bank).AuthorizeAsync(TestData.CardPayment(), CancellationToken.None));
    }

    [Fact]
    public async Task ANetworkFailure_MeansTheBankIsUnavailable()
    {
        StubHttpMessageHandler bank = new((_, _) => throw new HttpRequestException("Connection refused"));

        await Assert.ThrowsAsync<BankUnavailableException>(
            () => CreateClient(bank).AuthorizeAsync(TestData.CardPayment(), CancellationToken.None));
    }

    [Fact]
    public async Task ATimeout_MeansTheBankIsUnavailable()
    {
        StubHttpMessageHandler bank = new(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        await Assert.ThrowsAsync<BankUnavailableException>(
            () => CreateClient(bank, TimeSpan.FromMilliseconds(50)).AuthorizeAsync(TestData.CardPayment(), CancellationToken.None));
    }

    [Fact]
    public async Task CancellationByTheCaller_IsNotReportedAsUnavailable()
    {
        StubHttpMessageHandler bank = new(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using CancellationTokenSource cancellation = new(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateClient(bank).AuthorizeAsync(TestData.CardPayment(), cancellation.Token));
    }

    private static AcquiringBankClient CreateClient(StubHttpMessageHandler bank, TimeSpan? timeout = null)
    {
        return new AcquiringBankClient(new HttpClient(bank)
        {
            BaseAddress = new Uri("http://bank.test/"),
            Timeout = timeout ?? TimeSpan.FromSeconds(10)
        }, NullLogger<AcquiringBankClient>.Instance);
    }
}