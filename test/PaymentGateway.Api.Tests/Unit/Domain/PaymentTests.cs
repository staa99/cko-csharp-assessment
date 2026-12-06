using PaymentGateway.Api.Domain;

namespace PaymentGateway.Api.Tests.Unit.Domain;

public class PaymentTests
{
    [Fact]
    public void Create_StartsPendingAndKeepsOnlyTheLast4()
    {
        Guid id = Guid.NewGuid();
        CardPayment card = TestData.CardPayment();

        PendingPayment payment = PendingPayment.Create(id, card);

        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Equal(new PaymentDetails(id, card.CardNumber.Last4, card.Expiry, card.Amount), payment.Details);
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Unknown)]
    public void Authorize_KeepsTheDetailsAndRecordsTheCode(PaymentStatus from)
    {
        UnsettledPayment payment = CreateUnsettledPayment(from);
        AuthorizationCode authorizationCode = TestData.AuthorizationCode();

        AuthorizedPayment authorized = payment.Authorize(authorizationCode);

        Assert.Equal(PaymentStatus.Authorized, authorized.Status);
        Assert.Equal(payment.Details, authorized.Details);
        Assert.Equal(authorizationCode, authorized.AuthorizationCode);
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Unknown)]
    public void Decline_KeepsTheDetails(PaymentStatus from)
    {
        UnsettledPayment payment = CreateUnsettledPayment(from);

        DeclinedPayment declined = payment.Decline();

        Assert.Equal(PaymentStatus.Declined, declined.Status);
        Assert.Equal(payment.Details, declined.Details);
    }

    [Fact]
    public void MarkUnknown_KeepsTheDetails()
    {
        PendingPayment pending = TestData.PendingPayment();

        UnknownPayment unknown = pending.MarkUnknown();

        Assert.Equal(PaymentStatus.Unknown, unknown.Status);
        Assert.Equal(pending.Details, unknown.Details);
    }

    private static UnsettledPayment CreateUnsettledPayment(PaymentStatus status)
    {
        PendingPayment pending = TestData.PendingPayment();
        return status == PaymentStatus.Pending ? pending : pending.MarkUnknown();
    }
}