using System.Diagnostics;

using FluentValidation;
using FluentValidation.Results;

using Microsoft.AspNetCore.Mvc;

using PaymentGateway.Api.Application;
using PaymentGateway.Api.Domain;
using PaymentGateway.Api.Http.Contracts;
using PaymentGateway.Api.Http.Validation;

namespace PaymentGateway.Api.Http;

[Route("api/payments")]
[ApiController]
public class PaymentsController(IPaymentsRepository paymentsRepository, ILogger<PaymentsController> logger) : ControllerBase
{
    [HttpPost]
    [RejectMalformedPayment]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<RejectedPaymentResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<PaymentStatusResponse>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> PostPaymentAsync(
        PostPaymentRequest request,
        [FromServices] IValidator<PostPaymentRequest> validator,
        [FromServices] PaymentProcessor paymentProcessor,
        CancellationToken cancellationToken)
    {
        ValidationResult validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            logger.LogInformation(
                "Payment rejected: invalid {Fields}", validation.Errors.Select(error => error.PropertyName).Distinct());
            return UnprocessableEntity(validation.ToRejectedResponse());
        }

        Payment payment = await paymentProcessor.ProcessAsync(request.ToCardPayment(), cancellationToken);

        return payment switch
        {
            AuthorizedPayment authorized => StatusCode(StatusCodes.Status201Created, authorized.ToResponse()),
            DeclinedPayment declined => StatusCode(StatusCodes.Status201Created, declined.ToResponse()),
            UnknownPayment unknown => StatusCode(
                StatusCodes.Status502BadGateway,
                new PaymentStatusResponse(unknown.Id, unknown.Status.ToString())),
            _ => throw new UnreachableException($"Unhandled payment state {payment.GetType().Name}.")
        };
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<PaymentStatusResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<PaymentStatusResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetPaymentAsync(Guid id, CancellationToken cancellationToken)
    {
        Payment? payment = await paymentsRepository.GetAsync(id, cancellationToken);

        return payment switch
        {
            null => NotFound(new PaymentStatusResponse(id, "NotFound")),
            AuthorizedPayment authorized => Ok(authorized.ToResponse()),
            DeclinedPayment declined => Ok(declined.ToResponse()),
            // 503 until the contract can express non-final statuses; see README.
            UnsettledPayment unsettled => StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new PaymentStatusResponse(unsettled.Id, unsettled.Status.ToString())),
            _ => throw new UnreachableException($"Unhandled payment state {payment.GetType().Name}.")
        };
    }
}