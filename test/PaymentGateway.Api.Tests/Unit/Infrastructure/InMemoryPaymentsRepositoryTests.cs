using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Infrastructure.Persistence;

namespace PaymentGateway.Api.Tests.Unit.Infrastructure;

public class InMemoryPaymentsRepositoryTests
{
    private readonly InMemoryPaymentsRepository _repository = new();

    [Fact]
    public async Task Add_RejectsADuplicateId()
    {
        PendingPayment pending = TestData.PendingPayment();
        await _repository.AddAsync(pending, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _repository.AddAsync(pending, CancellationToken.None));
    }

    [Fact]
    public async Task Update_ReplacesTheCurrentState()
    {
        PendingPayment pending = TestData.PendingPayment();
        await _repository.AddAsync(pending, CancellationToken.None);
        AuthorizedPayment authorized = pending.Authorize(TestData.AuthorizationCode());

        await _repository.UpdateAsync(pending, authorized, CancellationToken.None);

        Assert.Equal(authorized, await _repository.GetAsync(pending.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Update_FromAStaleState_ThrowsAndKeepsTheStoredState()
    {
        PendingPayment pending = TestData.PendingPayment();
        await _repository.AddAsync(pending, CancellationToken.None);
        AuthorizedPayment authorized = pending.Authorize(TestData.AuthorizationCode());
        await _repository.UpdateAsync(pending, authorized, CancellationToken.None);

        PaymentConcurrencyException exception = await Assert.ThrowsAsync<PaymentConcurrencyException>(
            () => _repository.UpdateAsync(pending, pending.Decline(), CancellationToken.None));

        Assert.Equal(PaymentStatus.Pending, exception.Expected);
        Assert.Equal(PaymentStatus.Authorized, exception.Actual);
        Assert.Equal(authorized, await _repository.GetAsync(pending.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Update_OfAMissingPayment_ThrowsKeyNotFound()
    {
        PendingPayment pending = TestData.PendingPayment();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _repository.UpdateAsync(pending, pending.Decline(), CancellationToken.None));
    }

    [Fact]
    public async Task Update_ToADifferentPayment_Throws()
    {
        PendingPayment pending = TestData.PendingPayment();
        await _repository.AddAsync(pending, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _repository.UpdateAsync(pending, TestData.PendingPayment().Decline(), CancellationToken.None));
    }

    [Fact]
    public async Task ConcurrentReconciliationsOfTheSamePayment_ExactlyOneWins()
    {
        PendingPayment pending = TestData.PendingPayment();
        await _repository.AddAsync(pending, CancellationToken.None);
        UnknownPayment unknown = pending.MarkUnknown();
        await _repository.UpdateAsync(pending, unknown, CancellationToken.None);

        Payment[] outcomes = [unknown.Authorize(TestData.AuthorizationCode()), unknown.Decline()];
        Task<Payment?>[] attempts = outcomes
            .Select(outcome => Task.Run(async () =>
            {
                try
                {
                    await _repository.UpdateAsync(unknown, outcome, CancellationToken.None);
                    return outcome;
                }
                catch (PaymentConcurrencyException)
                {
                    return null;
                }
            }))
            .ToArray();

        Payment?[] results = await Task.WhenAll(attempts);

        Payment winner = Assert.Single(results.OfType<Payment>());
        Assert.Equal(winner, await _repository.GetAsync(pending.Id, CancellationToken.None));
    }
}