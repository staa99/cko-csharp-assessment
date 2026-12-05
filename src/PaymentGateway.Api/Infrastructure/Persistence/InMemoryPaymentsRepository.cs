using System.Collections.Concurrent;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Infrastructure.Persistence;

public sealed class InMemoryPaymentsRepository : IPaymentsRepository
{
    private readonly ConcurrentDictionary<Guid, Payment> _payments = new();

    public Task AddAsync(PendingPayment payment, CancellationToken cancellationToken)
    {
        return _payments.TryAdd(payment.Id, payment)
            ? Task.CompletedTask
            : throw new InvalidOperationException($"Payment {payment.Id} already exists.");
    }

    public Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return Task.FromResult(_payments.GetValueOrDefault(id));
    }

    public Task UpdateAsync(Payment current, Payment next, CancellationToken cancellationToken)
    {
        if (current.Id != next.Id)
        {
            throw new ArgumentException(
                $"Cannot replace payment {current.Id} with a different payment ({next.Id}).", nameof(next));
        }

        if (_payments.TryUpdate(current.Id, next, current))
        {
            return Task.CompletedTask;
        }

        if (!_payments.TryGetValue(current.Id, out Payment? stored))
        {
            throw new KeyNotFoundException($"Payment {current.Id} does not exist.");
        }

        throw new PaymentConcurrencyException(current.Id, current.Status, stored.Status);
    }
}