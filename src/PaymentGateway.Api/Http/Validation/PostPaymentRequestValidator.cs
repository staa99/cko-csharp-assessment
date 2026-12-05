using FluentValidation;

using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Http.Validation;

public sealed class PostPaymentRequestValidator : AbstractValidator<PostPaymentRequest>
{
    private static readonly string SupportedCurrencies = string.Join(", ", Currency.Supported);

    public PostPaymentRequestValidator(TimeProvider timeProvider)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.CardNumber)
            .NotEmpty().WithMessage("Card number is required.")
            .Must(value => CardNumber.TryParse(value, out _)).WithMessage("Card number must be 14-19 digits.");

        RuleFor(request => request.ExpiryMonth)
            .NotNull().WithMessage("Expiry month is required.")
            .Must(month => CardExpiry.IsValidMonth(month!.Value)).WithMessage("Expiry month must be between 1 and 12.");

        RuleFor(request => request.ExpiryYear)
            .NotNull().WithMessage("Expiry year is required.")
            .Must((request, year) => IsInTheFuture(request.ExpiryMonth!.Value, year!.Value, timeProvider))
            .WithMessage("Card expiry must be in the future.")
            .When(request => request.ExpiryMonth is { } month && CardExpiry.IsValidMonth(month), ApplyConditionTo.CurrentValidator);

        RuleFor(request => request.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Must(value => Currency.TryParse(value, out _)).WithMessage($"Currency must be one of {SupportedCurrencies}.");

        RuleFor(request => request.Amount)
            .NotNull().WithMessage("Amount is required.")
            .GreaterThan(0).WithMessage("Amount must be greater than 0.");

        RuleFor(request => request.Cvv)
            .NotEmpty().WithMessage("CVV is required.")
            .Must(value => Cvv.TryParse(value, out _)).WithMessage("CVV must be 3-4 digits.");
    }

    private static bool IsInTheFuture(int month, int year, TimeProvider timeProvider)
    {
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        return CardExpiry.TryCreate(month, year, out CardExpiry? expiry) && !expiry.IsExpiredOn(today);
    }
}