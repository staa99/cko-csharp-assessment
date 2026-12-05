namespace PaymentGateway.Api.Domain;

// Holds the full card number and CVV: pass it to the bank only; never store it.
public sealed record CardPayment(CardNumber CardNumber, CardExpiry Expiry, Money Amount, Cvv Cvv);