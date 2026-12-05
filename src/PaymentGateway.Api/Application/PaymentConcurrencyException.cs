using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application;

public sealed class PaymentConcurrencyException(Guid paymentId, PaymentStatus expected, PaymentStatus actual)
    : Exception($"Payment {paymentId} was expected to be {expected} but is {actual}.")
{
    public Guid PaymentId { get; } = paymentId;
    public PaymentStatus Expected { get; } = expected;
    public PaymentStatus Actual { get; } = actual;
}