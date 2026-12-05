using System.Text.Json.Serialization;

using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Infrastructure.Bank;

internal sealed class BankPaymentRequest
{
    [JsonPropertyName("card_number")]
    public required string CardNumber { get; init; }

    [JsonPropertyName("expiry_date")]
    public required string ExpiryDate { get; init; }

    [JsonPropertyName("currency")]
    public required string Currency { get; init; }

    [JsonPropertyName("amount")]
    public required long Amount { get; init; }

    [JsonPropertyName("cvv")]
    public required string Cvv { get; init; }

    public static BankPaymentRequest From(CardPayment card)
    {
        return new BankPaymentRequest
        {
            CardNumber = card.CardNumber.Reveal(),
            ExpiryDate = $"{card.Expiry.Month:D2}/{card.Expiry.Year:D4}",
            Currency = card.Amount.Currency.Code,
            Amount = card.Amount.MinorUnits,
            Cvv = card.Cvv.Reveal()
        };
    }
}