namespace PaymentGateway.Api.Http.Contracts;

public sealed record RejectedPaymentResponse(IReadOnlyList<string> Errors)
{
    public string Status => "Rejected";
}