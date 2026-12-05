using System.Diagnostics.CodeAnalysis;

namespace PaymentGateway.Api.Domain;

public sealed record CardExpiry
{
    private CardExpiry(int month, int year)
    {
        Month = month;
        Year = year;
    }

    public int Month { get; }

    public int Year { get; }

    public static bool IsValidMonth(int month)
    {
        return month is >= 1 and <= 12;
    }

    public static bool TryCreate(int month, int year, [NotNullWhen(true)] out CardExpiry? expiry)
    {
        expiry = IsValidMonth(month) && year >= 1 ? new CardExpiry(month, year) : null;
        return expiry is not null;
    }

    public static CardExpiry Create(int month, int year)
    {
        return TryCreate(month, year, out CardExpiry? expiry)
            ? expiry
            : throw new ArgumentOutOfRangeException(nameof(month), $"{month}/{year} is not a valid card expiry.");
    }

    public bool IsExpiredOn(DateOnly date)
    {
        return date.Year > Year || (date.Year == Year && date.Month > Month);
    }
}