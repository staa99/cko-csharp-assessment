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
}