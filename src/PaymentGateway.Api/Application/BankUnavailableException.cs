namespace PaymentGateway.Api.Application;

public sealed class BankUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);