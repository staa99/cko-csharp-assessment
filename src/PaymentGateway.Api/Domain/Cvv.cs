using System.Diagnostics.CodeAnalysis;

namespace PaymentGateway.Api.Domain;

public sealed record Cvv
{
    private readonly string _value;

    private Cvv(string value)
    {
        _value = value;
    }

    public static bool TryParse(string? value, [NotNullWhen(true)] out Cvv? cvv)
    {
        cvv = value is { Length: 3 or 4 } && value.All(char.IsAsciiDigit)
            ? new Cvv(value)
            : null;
        return cvv is not null;
    }

    public static Cvv Parse(string value)
    {
        return TryParse(value, out Cvv? cvv)
            ? cvv
            : throw new FormatException("A CVV must be 3-4 digits.");
    }

    public string Reveal()
    {
        return _value;
    }

    public override string ToString()
    {
        return "***";
    }
}