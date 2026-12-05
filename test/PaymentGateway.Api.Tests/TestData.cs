using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Tests;

internal static class TestData
{
    private static Random Random => Random.Shared;

    public static string Digits(int length)
    {
        return string.Create(length, Random, static (span, random) =>
        {
            for (int i = 0; i < span.Length; i++)
            {
                span[i] = (char)('0' + random.Next(10));
            }
        });
    }

    public static CardNumber CardNumber(int? length = null)
    {
        return Domain.CardNumber.Parse(Digits(length ?? Random.Next(14, 20)));
    }

    public static Cvv Cvv()
    {
        return Domain.Cvv.Parse(Digits(Random.Next(3, 5)));
    }

    public static CardExpiry FutureExpiry()
    {
        return CardExpiry.Create(Random.Next(1, 13), DateTime.UtcNow.Year + Random.Next(1, 11));
    }

    public static Currency Currency()
    {
        return Domain.Currency.Supported[Random.Next(Domain.Currency.Supported.Count)];
    }

    public static Money Money()
    {
        return new Money(Random.NextInt64(1, 10_000_000), Currency());
    }

    public static CardPayment CardPayment(
        CardNumber? cardNumber = null,
        CardExpiry? expiry = null,
        Money? amount = null,
        Cvv? cvv = null)
    {
        return new CardPayment(cardNumber ?? CardNumber(), expiry ?? FutureExpiry(), amount ?? Money(), cvv ?? Cvv());
    }

    public static PendingPayment PendingPayment(CardPayment? card = null)
    {
        return Domain.PendingPayment.Create(Guid.NewGuid(), card ?? CardPayment());
    }

    public static PostPaymentRequest PostPaymentRequest()
    {
        CardExpiry expiry = FutureExpiry();
        Money amount = Money();
        return new PostPaymentRequest
        {
            CardNumber = CardNumber().Reveal(),
            ExpiryMonth = expiry.Month,
            ExpiryYear = expiry.Year,
            Currency = amount.Currency.Code,
            Amount = amount.MinorUnits,
            Cvv = Cvv().Reveal()
        };
    }

    public static AuthorizationCode AuthorizationCode()
    {
        return Domain.AuthorizationCode.Parse(Guid.NewGuid().ToString());
    }
}