using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

using PaymentGateway.Api.Http.Contracts;

namespace PaymentGateway.Api.Http.Validation;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class RejectMalformedPaymentAttribute : ActionFilterAttribute
{
    public RejectMalformedPaymentAttribute()
    {
        // Must run before [ApiController]'s automatic 400, which has order -2000.
        Order = -3000;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            RejectedPaymentResponse response = context.ModelState.ToRejectedResponse();
            context.HttpContext.RequestServices.GetRequiredService<ILogger<RejectMalformedPaymentAttribute>>()
                .LogInformation("Payment rejected as malformed: {Error}", response.Errors);
            context.Result = new UnprocessableEntityObjectResult(response);
        }
    }
}