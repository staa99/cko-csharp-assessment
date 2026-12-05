using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Application;

public interface IPaymentsRepository
{
    Task AddAsync(PendingPayment payment, CancellationToken cancellationToken);

    Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// Replaces current with next only if current is still the stored value.
    Task UpdateAsync(Payment current, Payment next, CancellationToken cancellationToken);
}