namespace PaymentGateway.Api.Domain;

public sealed record PaymentDetails(Guid Id, string Last4, CardExpiry Expiry, Money Amount);

public abstract record Payment(PaymentDetails Details)
{
    public Guid Id => Details.Id;

    public abstract PaymentStatus Status { get; }
}

public abstract record UnsettledPayment(PaymentDetails Details) : Payment(Details)
{
    public AuthorizedPayment Authorize(AuthorizationCode authorizationCode)
    {
        return new AuthorizedPayment(Details, authorizationCode);
    }

    public DeclinedPayment Decline()
    {
        return new DeclinedPayment(Details);
    }
}

public sealed record PendingPayment(PaymentDetails Details) : UnsettledPayment(Details)
{
    public override PaymentStatus Status => PaymentStatus.Pending;

    public static PendingPayment Create(Guid id, CardPayment card)
    {
        return new PendingPayment(new PaymentDetails(id, card.CardNumber.Last4, card.Expiry, card.Amount));
    }

    public UnknownPayment MarkUnknown()
    {
        return new UnknownPayment(Details);
    }
}

public sealed record UnknownPayment(PaymentDetails Details) : UnsettledPayment(Details)
{
    public override PaymentStatus Status => PaymentStatus.Unknown;
}

public sealed record AuthorizedPayment(PaymentDetails Details, AuthorizationCode AuthorizationCode) : Payment(Details)
{
    public override PaymentStatus Status => PaymentStatus.Authorized;
}

public sealed record DeclinedPayment(PaymentDetails Details) : Payment(Details)
{
    public override PaymentStatus Status => PaymentStatus.Declined;
}