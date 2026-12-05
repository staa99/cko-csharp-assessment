using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application;

public sealed class PaymentProcessor(
    IPaymentsRepository paymentsRepository,
    IAcquiringBank acquiringBank,
    ILogger<PaymentProcessor> logger)
{
    /// <returns>An AuthorizedPayment, DeclinedPayment or UnknownPayment.</returns>
    public async Task<Payment> ProcessAsync(CardPayment card, CancellationToken cancellationToken)
    {
        PendingPayment pending = PendingPayment.Create(Guid.NewGuid(), card);
        await paymentsRepository.AddAsync(pending, cancellationToken);
        logger.LogInformation("Payment {PaymentId} for card ending {CardLast4} is pending", pending.Id, pending.Details.Last4);

        Payment result = await AuthorizeAsync(pending, card);
        await paymentsRepository.UpdateAsync(pending, result, CancellationToken.None);
        logger.LogInformation("Payment {PaymentId} is {PaymentStatus}", result.Id, result.Status);
        return result;
    }

    private async Task<Payment> AuthorizeAsync(PendingPayment pending, CardPayment card)
    {
        try
        {
            return await acquiringBank.AuthorizeAsync(card, CancellationToken.None) switch
            {
                BankAuthorizationResult.Authorized authorized => pending.Authorize(authorized.AuthorizationCode),
                BankAuthorizationResult.Declined => pending.Decline(),
                { } unexpected => throw new InvalidOperationException(
                    $"Unexpected bank result {unexpected.GetType().Name}.")
            };
        }
        catch (BankUnavailableException exception)
        {
            logger.LogWarning(exception, "The bank outcome for payment {PaymentId} is unknown", pending.Id);
            return pending.MarkUnknown();
        }
    }
}