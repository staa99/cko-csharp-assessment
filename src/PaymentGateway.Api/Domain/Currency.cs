using System.Diagnostics.CodeAnalysis;

namespace PaymentGateway.Api.Domain;

public sealed class Currency
{
    public static readonly Currency GBP = new("GBP");
    public static readonly Currency USD = new("USD");
    public static readonly Currency EUR = new("EUR");

    public static IReadOnlyList<Currency> Supported { get; } = [GBP, USD, EUR];

    private Currency(string code)
    {
        Code = code;
    }

    public string Code { get; }

    public static bool TryParse(string? code, [NotNullWhen(true)] out Currency? currency)
    {
        currency = Supported.FirstOrDefault(supported => string.Equals(supported.Code, code, StringComparison.Ordinal));
        return currency is not null;
    }

    public static Currency Parse(string code)
    {
        return TryParse(code, out Currency? currency)
            ? currency
            : throw new FormatException($"'{code}' is not a supported currency.");
    }

    public override string ToString()
    {
        return Code;
    }
}