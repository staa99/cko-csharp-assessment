namespace PaymentGateway.Api.Http.Contracts;

public sealed record PaymentResponse
{
    public required Guid Id { get; init; }
    public required PaymentResponseStatus Status { get; init; }
    public required string CardNumberLastFour { get; init; }
    public required int ExpiryMonth { get; init; }
    public required int ExpiryYear { get; init; }
    public required string Currency { get; init; }
    public required long Amount { get; init; }
}

public enum PaymentResponseStatus
{
    Authorized,
    Declined
}