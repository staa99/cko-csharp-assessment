using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class CardPaymentTests
{
    // Fixed values: random digits could contain the CVV by chance.
    [Fact]
    public void ToString_NeverContainsTheCardNumberOrCvv()
    {
        CardPayment card = new(
            CardNumber.Parse("4000000000001234"),
            CardExpiry.Create(4, 2030),
            new Money(1050, Currency.GBP),
            Cvv.Parse("987"));

        string text = card.ToString();

        Assert.DoesNotContain("4000000000001234", text);
        Assert.DoesNotContain("987", text);
        Assert.Contains("****1234", text);
        Assert.Contains("MinorUnits = 1050", text);
    }
}