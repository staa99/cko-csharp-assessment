using FluentValidation.Results;

using Microsoft.AspNetCore.Mvc.ModelBinding;

using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Http;

internal static class PaymentMappings
{
    private const string MalformedBodyError = "The request body must be a JSON object.";

    // System.Text.Json stops at the first field it can't read and reports it by its JSON path.
    private static readonly Dictionary<string, string> FieldTypeErrors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["$.cardNumber"] = "Card number must be a string.",
        ["$.expiryMonth"] = "Expiry month must be a whole number.",
        ["$.expiryYear"] = "Expiry year must be a whole number.",
        ["$.currency"] = "Currency must be a string.",
        ["$.amount"] = "Amount must be a whole number.",
        ["$.cvv"] = "CVV must be a string."
    };

    public static CardPayment ToCardPayment(this PostPaymentRequest request)
    {
        return new CardPayment(
            CardNumber.Parse(request.CardNumber!),
            CardExpiry.Create(request.ExpiryMonth!.Value, request.ExpiryYear!.Value),
            new Money(request.Amount!.Value, Currency.Parse(request.Currency!)),
            Cvv.Parse(request.Cvv!));
    }

    public static RejectedPaymentResponse ToRejectedResponse(this ValidationResult result)
    {
        return new RejectedPaymentResponse(result.Errors.Select(error => error.ErrorMessage).ToList());
    }

    public static RejectedPaymentResponse ToRejectedResponse(this ModelStateDictionary modelState)
    {
        string? fieldError = modelState.Keys
            .Select(key => FieldTypeErrors.GetValueOrDefault(key))
            .FirstOrDefault(error => error is not null);
        return new RejectedPaymentResponse([fieldError ?? MalformedBodyError]);
    }

    public static PaymentResponse ToResponse(this AuthorizedPayment payment)
    {
        return ToResponse(payment.Details, PaymentResponseStatus.Authorized);
    }

    public static PaymentResponse ToResponse(this DeclinedPayment payment)
    {
        return ToResponse(payment.Details, PaymentResponseStatus.Declined);
    }

    private static PaymentResponse ToResponse(PaymentDetails details, PaymentResponseStatus status)
    {
        return new PaymentResponse
        {
            Id = details.Id,
            Status = status,
            CardNumberLastFour = details.Last4,
            ExpiryMonth = details.Expiry.Month,
            ExpiryYear = details.Expiry.Year,
            Currency = details.Amount.Currency.Code,
            Amount = details.Amount.MinorUnits
        };
    }
}