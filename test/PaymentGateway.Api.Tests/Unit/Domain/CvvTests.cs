using System.Text.Json;

using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class CvvTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void TryParse_AcceptsThreeOrFourDigits(int length)
    {
        string digits = TestData.Digits(length);

        Assert.True(Cvv.TryParse(digits, out Cvv? cvv));
        Assert.Equal(digits, cvv.Reveal());
    }

    [Theory]
    [InlineData("12")]
    [InlineData("12345")]
    [InlineData("\u0661\u0662\u0663")]
    [InlineData(null)]
    public void TryParse_RejectsAnythingElse(string? value)
    {
        Assert.False(Cvv.TryParse(value, out _));
    }

    [Fact]
    public void ToString_IsMasked()
    {
        Assert.Equal("***", TestData.Cvv().ToString());
    }

    [Fact]
    public void Serializing_NeverIncludesTheValue()
    {
        Cvv cvv = Cvv.Parse("987");

        Assert.DoesNotContain("987", JsonSerializer.Serialize(cvv));
    }
}