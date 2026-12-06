using FluentValidation.TestHelper;

using PaymentGateway.Api.Http.Contracts;
using PaymentGateway.Api.Http.Validation;

namespace PaymentGateway.Api.Tests.Unit.Http;

public class PostPaymentRequestValidatorTests
{
    private readonly PostPaymentRequestValidator _validator = new(TimeProvider.System);

    [Fact]
    public void AValidRequest_Passes()
    {
        _validator.TestValidate(TestData.PostPaymentRequest()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AnEmptyRequest_ReportsEveryFieldAsRequired()
    {
        TestValidationResult<PostPaymentRequest> result = _validator.TestValidate(new PostPaymentRequest());

        Assert.Equal(
            new Dictionary<string, string>
            {
                [nameof(PostPaymentRequest.CardNumber)] = "Card number is required.",
                [nameof(PostPaymentRequest.ExpiryMonth)] = "Expiry month is required.",
                [nameof(PostPaymentRequest.ExpiryYear)] = "Expiry year is required.",
                [nameof(PostPaymentRequest.Currency)] = "Currency is required.",
                [nameof(PostPaymentRequest.Amount)] = "Amount is required.",
                [nameof(PostPaymentRequest.Cvv)] = "CVV is required."
            },
            result.Errors.ToDictionary(error => error.PropertyName, error => error.ErrorMessage));
    }

    [Fact]
    public void AnInvalidCardNumber_IsRejected()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest() with { CardNumber = TestData.Digits(13) };

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.CardNumber)
            .WithErrorMessage("Card number must be 14-19 digits.")
            .Only();
    }

    [Fact]
    public void AnInvalidMonth_IsRejectedWithoutAnExpiryError()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest() with { ExpiryMonth = 13 };

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.ExpiryMonth)
            .WithErrorMessage("Expiry month must be between 1 and 12.")
            .Only();
    }

    [Fact]
    public void Expiry_AcceptsTheCurrentMonth()
    {
        PostPaymentRequestValidator validator = new(FixedTimeProvider.On(2026, 6, 15));
        PostPaymentRequest request = TestData.PostPaymentRequest() with { ExpiryMonth = 6, ExpiryYear = 2026 };

        validator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(5, 2026)]
    [InlineData(6, 26)]
    [InlineData(6, 0)]
    public void Expiry_InThePast_IsRejected(int month, int year)
    {
        PostPaymentRequestValidator validator = new(FixedTimeProvider.On(2026, 6, 15));
        PostPaymentRequest request = TestData.PostPaymentRequest() with { ExpiryMonth = month, ExpiryYear = year };

        validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.ExpiryYear)
            .WithErrorMessage("Card expiry must be in the future.")
            .Only();
    }

    [Fact]
    public void AnUnsupportedCurrency_IsRejected()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest() with { Currency = "JPY" };

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Currency)
            .WithErrorMessage("Currency must be one of GBP, USD, EUR.")
            .Only();
    }

    [Fact]
    public void AZeroAmount_IsRejected()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest() with { Amount = 0 };

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Amount)
            .WithErrorMessage("Amount must be greater than 0.")
            .Only();
    }

    [Fact]
    public void AnInvalidCvv_IsRejected()
    {
        PostPaymentRequest request = TestData.PostPaymentRequest() with { Cvv = "12" };

        _validator.TestValidate(request)
            .ShouldHaveValidationErrorFor(r => r.Cvv)
            .WithErrorMessage("CVV must be 3-4 digits.")
            .Only();
    }
}