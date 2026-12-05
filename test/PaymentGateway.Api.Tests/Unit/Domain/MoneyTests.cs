using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class MoneyTests
{
    [Fact]
    public void Equality_ComparesCurrencyAsWellAsMinorUnits()
    {
        Money money = TestData.Money();
        Currency otherCurrency = Currency.Supported.First(currency => currency != money.Currency);

        Assert.Equal(new Money(money.MinorUnits, money.Currency), money);
        Assert.NotEqual(money with { Currency = otherCurrency }, money);
    }
}