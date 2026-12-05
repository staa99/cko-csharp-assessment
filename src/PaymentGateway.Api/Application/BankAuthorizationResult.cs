using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application;

public abstract record BankAuthorizationResult
{
    private BankAuthorizationResult()
    {
    }

    public sealed record Authorized(AuthorizationCode AuthorizationCode) : BankAuthorizationResult;

    public sealed record Declined : BankAuthorizationResult;
}