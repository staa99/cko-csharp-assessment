namespace PaymentGateway.Api.Http.Contracts;

public sealed record PostPaymentRequest
{
    public string? CardNumber { get; init; }
    public int? ExpiryMonth { get; init; }
    public int? ExpiryYear { get; init; }
    public string? Currency { get; init; }
    public long? Amount { get; init; }
    public string? Cvv { get; init; }

    // Leaves out the card number and CVV, which the generated record ToString() would print.
    public override string ToString()
    {
        return $"{nameof(PostPaymentRequest)} {{ {nameof(ExpiryMonth)} = {ExpiryMonth}, {nameof(ExpiryYear)} = {ExpiryYear}, " +
            $"{nameof(Currency)} = {Currency}, {nameof(Amount)} = {Amount} }}";
    }
}