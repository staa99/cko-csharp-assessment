using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class AuthorizationCodeTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void TryParse_RejectsMissingValues(string? value)
    {
        Assert.False(AuthorizationCode.TryParse(value, out _));
    }
}