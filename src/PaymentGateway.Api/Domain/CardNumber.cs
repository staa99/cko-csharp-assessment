using System.Diagnostics.CodeAnalysis;

namespace PaymentGateway.Api.Domain;

public sealed record CardNumber
{
    private readonly string _value;

    private CardNumber(string value)
    {
        _value = value;
    }

    public string Last4 => _value[^4..];

    public static bool TryParse(string? value, [NotNullWhen(true)] out CardNumber? cardNumber)
    {
        cardNumber = value is { Length: >= 14 and <= 19 } && value.All(char.IsAsciiDigit)
            ? new CardNumber(value)
            : null;
        return cardNumber is not null;
    }

    public static CardNumber Parse(string value)
    {
        return TryParse(value, out CardNumber? cardNumber)
            ? cardNumber
            : throw new FormatException("A card number must be 14-19 digits.");
    }

    public string Reveal()
    {
        return _value;
    }

    public override string ToString()
    {
        return $"****{Last4}";
    }
}