using Microsoft.Extensions.Logging.Abstractions;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Infrastructure.Persistence;

namespace PaymentGateway.Api.Tests.Unit.Application;

public class PaymentProcessorTests
{
    private readonly InMemoryPaymentsRepository _repository = new();
    private readonly FakeAcquiringBank _bank = new();
    private readonly CardPayment _card = TestData.CardPayment();

    [Fact]
    public async Task AnAuthorizedPayment_IsStoredWithTheAuthorizationCode()
    {
        AuthorizationCode code = TestData.AuthorizationCode();
        _bank.Respond = _ => new BankAuthorizationResult.Authorized(code);

        Payment payment = await CreateProcessor().ProcessAsync(_card, CancellationToken.None);

        AuthorizedPayment authorized = Assert.IsType<AuthorizedPayment>(payment);
        Assert.Equal(code, authorized.AuthorizationCode);
        Assert.Same(_card, _bank.LastCard);
        Assert.Equal(payment, await _repository.GetAsync(payment.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ADeclinedPayment_IsStoredAsDeclined()
    {
        _bank.Respond = _ => new BankAuthorizationResult.Declined();

        Payment payment = await CreateProcessor().ProcessAsync(_card, CancellationToken.None);

        Assert.IsType<DeclinedPayment>(payment);
        Assert.Equal(payment, await _repository.GetAsync(payment.Id, CancellationToken.None));
    }

    [Fact]
    public async Task WhenTheBankIsUnavailable_ThePaymentIsStoredAsUnknown()
    {
        _bank.Respond = _ => throw new BankUnavailableException("The bank could not be reached.");

        Payment payment = await CreateProcessor().ProcessAsync(_card, CancellationToken.None);

        Assert.IsType<UnknownPayment>(payment);
        Assert.Equal(payment, await _repository.GetAsync(payment.Id, CancellationToken.None));
    }

    [Fact]
    public async Task TheBankCall_IgnoresTheCallersCancellation()
    {
        using CancellationTokenSource caller = new();
        _bank.Respond = _ =>
        {
            caller.Cancel();
            return new BankAuthorizationResult.Declined();
        };

        Payment payment = await CreateProcessor().ProcessAsync(_card, caller.Token);

        Assert.False(_bank.LastCancellationToken.CanBeCanceled);
        Assert.Equal(payment, await _repository.GetAsync(payment.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ThePaymentIsStoredAsPending_BeforeTheBankIsCalled()
    {
        List<string> calls = [];
        RecordingPaymentsRepository repository = new(_repository, calls);
        _bank.Respond = _ =>
        {
            calls.Add("bank");
            return new BankAuthorizationResult.Declined();
        };

        await new PaymentProcessor(repository, _bank, NullLogger<PaymentProcessor>.Instance).ProcessAsync(_card, CancellationToken.None);

        Assert.Equal(["add Pending", "bank", "update Pending -> Declined"], calls);
    }

    private PaymentProcessor CreateProcessor()
    {
        return new PaymentProcessor(_repository, _bank, NullLogger<PaymentProcessor>.Instance);
    }

    private sealed class RecordingPaymentsRepository(IPaymentsRepository inner, List<string> calls) : IPaymentsRepository
    {
        public Task AddAsync(PendingPayment payment, CancellationToken cancellationToken)
        {
            calls.Add($"add {payment.Status}");
            return inner.AddAsync(payment, cancellationToken);
        }

        public Task<Payment?> GetAsync(Guid id, CancellationToken cancellationToken)
        {
            return inner.GetAsync(id, cancellationToken);
        }

        public Task UpdateAsync(Payment current, Payment next, CancellationToken cancellationToken)
        {
            calls.Add($"update {current.Status} -> {next.Status}");
            return inner.UpdateAsync(current, next, cancellationToken);
        }
    }

    private sealed class FakeAcquiringBank : IAcquiringBank
    {
        public Func<CardPayment, BankAuthorizationResult> Respond { get; set; } = _ => new BankAuthorizationResult.Declined();

        public CardPayment? LastCard { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public Task<BankAuthorizationResult> AuthorizeAsync(CardPayment card, CancellationToken cancellationToken)
        {
            LastCard = card;
            LastCancellationToken = cancellationToken;
            return Task.FromResult(Respond(card));
        }
    }
}