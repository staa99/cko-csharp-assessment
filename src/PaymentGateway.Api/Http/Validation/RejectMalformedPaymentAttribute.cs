using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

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
            context.HttpContext.RequestServices.GetRequiredService<ILogger<RejectMalformedPaymentAttribute>>()
                .LogInformation("Payment rejected: malformed body at {Paths}", context.ModelState.Keys);
            context.Result = new UnprocessableEntityObjectResult(context.ModelState.ToRejectedResponse());
        }
    }
}