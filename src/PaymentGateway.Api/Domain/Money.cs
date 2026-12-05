namespace PaymentGateway.Api.Domain;

public sealed record Money(long MinorUnits, Currency Currency);