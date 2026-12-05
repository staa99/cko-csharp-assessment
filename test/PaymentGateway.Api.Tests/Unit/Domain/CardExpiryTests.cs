using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class CardExpiryTests
{
    [Theory]
    [InlineData(0, 2030)]
    [InlineData(13, 2030)]
    [InlineData(6, 0)]
    public void TryCreate_RejectsOutOfRangeValues(int month, int year)
    {
        Assert.False(CardExpiry.TryCreate(month, year, out _));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(12, 9999)]
    public void TryCreate_AcceptsBoundaryValues(int month, int year)
    {
        Assert.True(CardExpiry.TryCreate(month, year, out CardExpiry? expiry));
        Assert.Equal(month, expiry.Month);
        Assert.Equal(year, expiry.Year);
    }

    [Theory]
    [InlineData("2026-06-30", false)]
    [InlineData("2026-07-01", true)]
    [InlineData("2025-12-31", false)]
    [InlineData("2027-01-01", true)]
    public void IsExpiredOn_ExpiresAfterTheExpiryMonth(string date, bool expected)
    {
        CardExpiry expiry = CardExpiry.Create(6, 2026);

        Assert.Equal(expected, expiry.IsExpiredOn(DateOnly.Parse(date)));
    }
}