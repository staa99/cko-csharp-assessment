using System.Diagnostics.CodeAnalysis;

namespace PaymentGateway.Api.Domain;

public sealed record AuthorizationCode
{
    private AuthorizationCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static bool TryParse(string? value, [NotNullWhen(true)] out AuthorizationCode? authorizationCode)
    {
        authorizationCode = string.IsNullOrWhiteSpace(value) ? null : new AuthorizationCode(value);
        return authorizationCode is not null;
    }

    public static AuthorizationCode Parse(string value)
    {
        return TryParse(value, out AuthorizationCode? authorizationCode)
            ? authorizationCode
            : throw new FormatException("An authorization code must not be empty.");
    }

    public override string ToString()
    {
        return Value;
    }
}