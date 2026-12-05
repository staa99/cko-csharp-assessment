using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Infrastructure.Bank;

internal sealed class AcquiringBankClient(HttpClient httpClient, ILogger<AcquiringBankClient> logger) : IAcquiringBank
{
    public async Task<BankAuthorizationResult> AuthorizeAsync(CardPayment card, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage message = await httpClient.PostAsJsonAsync("payments", BankPaymentRequest.From(card), cancellationToken);
            if (message.StatusCode == HttpStatusCode.BadRequest)
            {
                logger.LogWarning("The bank rejected the payment request as invalid; treating the payment as declined");
                return new BankAuthorizationResult.Declined();
            }

            if (!message.IsSuccessStatusCode)
            {
                throw new BankUnavailableException($"The bank returned HTTP {(int)message.StatusCode}.");
            }

            await using Stream body = await message.Content.ReadAsStreamAsync(cancellationToken);
            return ToResult(await JsonSerializer.DeserializeAsync<BankPaymentResponse>(body, cancellationToken: cancellationToken));
        }
        catch (HttpRequestException exception)
        {
            throw new BankUnavailableException("The bank could not be reached.", exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new BankUnavailableException("The bank did not respond in time.", exception);
        }
        catch (JsonException exception)
        {
            throw new BankUnavailableException("The bank returned malformed JSON.", exception);
        }
    }

    private static BankAuthorizationResult ToResult(BankPaymentResponse? response)
    {
        return response switch
        {
            { Authorized: true } when AuthorizationCode.TryParse(response.AuthorizationCode, out AuthorizationCode? code)
                => new BankAuthorizationResult.Authorized(code),
            { Authorized: false } => new BankAuthorizationResult.Declined(),
            _ => throw new BankUnavailableException("The bank returned an unrecognised response.")
        };
    }
}