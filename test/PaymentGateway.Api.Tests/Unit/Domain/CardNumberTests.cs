using System.Text.Json;

using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class CardNumberTests
{
    [Theory]
    [InlineData(14)]
    [InlineData(19)]
    public void TryParse_AcceptsDigitsOfValidLength(int length)
    {
        string digits = TestData.Digits(length);

        Assert.True(CardNumber.TryParse(digits, out CardNumber? cardNumber));
        Assert.Equal(digits, cardNumber.Reveal());
    }

    [Theory]
    [InlineData(13)]
    [InlineData(20)]
    public void TryParse_RejectsInvalidLengths(int length)
    {
        Assert.False(CardNumber.TryParse(TestData.Digits(length), out _));
    }

    [Theory]
    [InlineData("4000 0000 0000 1234")]
    [InlineData("\u0664\u0660\u0660\u0660\u0660\u0660\u0660\u0660\u0660\u0660\u0660\u0660\u0661\u0662\u0663\u0664")]
    [InlineData(null)]
    public void TryParse_RejectsAnythingButAsciiDigits(string? value)
    {
        Assert.False(CardNumber.TryParse(value, out _));
    }

    [Fact]
    public void Last4_KeepsLeadingZeros()
    {
        Assert.Equal("0123", CardNumber.Parse(TestData.Digits(12) + "0123").Last4);
    }

    [Fact]
    public void ToString_IsMasked()
    {
        CardNumber cardNumber = TestData.CardNumber();

        Assert.Equal($"****{cardNumber.Last4}", cardNumber.ToString());
    }

    [Fact]
    public void Serializing_NeverIncludesTheFullNumber()
    {
        CardNumber cardNumber = TestData.CardNumber();

        Assert.DoesNotContain(cardNumber.Reveal(), JsonSerializer.Serialize(cardNumber));
    }
}