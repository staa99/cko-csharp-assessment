using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application;

public interface IAcquiringBank
{
    /// <exception cref="BankUnavailableException">The bank's outcome is unknown.</exception>
    Task<BankAuthorizationResult> AuthorizeAsync(CardPayment card, CancellationToken cancellationToken);
}