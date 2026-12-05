using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http;
using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Tests.Unit.Http;

public class PaymentMappingsTests
{
    [Fact]
    public void ToCardPayment_MapsEveryField()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest();

        CardPayment card = request.ToCardPayment();

        Assert.Equal(request.CardNumber, card.CardNumber.Reveal());
        Assert.Equal(request.ExpiryMonth, card.Expiry.Month);
        Assert.Equal(request.ExpiryYear, card.Expiry.Year);
        Assert.Equal(request.Currency, card.Amount.Currency.Code);
        Assert.Equal(request.Amount, card.Amount.MinorUnits);
        Assert.Equal(request.Cvv, card.Cvv.Reveal());
    }
}