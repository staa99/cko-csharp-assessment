using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class CurrencyTests
{
    [Fact]
    public void Supported_IsExactlyGbpUsdEur()
    {
        Assert.Equal(["GBP", "USD", "EUR"], Currency.Supported.Select(currency => currency.Code));
    }

    [Theory]
    [InlineData("GBP")]
    [InlineData("USD")]
    [InlineData("EUR")]
    public void TryParse_ReturnsTheSupportedInstance(string code)
    {
        Assert.True(Currency.TryParse(code, out Currency? currency));
        Assert.Same(Currency.Supported.Single(supported => supported.Code == code), currency);
    }

    [Theory]
    [InlineData("JPY")]
    [InlineData("gbp")]
    [InlineData(null)]
    public void TryParse_RejectsAnythingElse(string? code)
    {
        Assert.False(Currency.TryParse(code, out _));
    }
}