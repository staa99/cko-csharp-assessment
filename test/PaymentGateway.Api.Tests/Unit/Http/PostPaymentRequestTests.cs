using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Tests.Unit.Http;

public class PostPaymentRequestTests
{
    // Fixed values: random digits could contain the CVV by chance.
    [Fact]
    public void ToString_NeverContainsTheCardNumberOrCvv()
    {
        PostPaymentRequest request = new()
        {
            CardNumber = "4000000000001234",
            ExpiryMonth = 4,
            ExpiryYear = 2030,
            Currency = "GBP",
            Amount = 1050,
            Cvv = "987"
        };

        string text = request.ToString();

        Assert.DoesNotContain("4000000000001234", text);
        Assert.DoesNotContain("987", text);
        Assert.Contains("Amount = 1050", text);
    }
}