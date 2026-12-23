using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace ContractInvoice.Api.Services.Authorization;

public sealed class MvcAccessDeniedResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context,
        AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        var acceptsHtml = context.Request.GetTypedHeaders().Accept?
            .Any(media => string.Equals(media.MediaType.Value, "text/html",
                StringComparison.OrdinalIgnoreCase)) == true;

        if (authorizeResult.Forbidden &&
            context.User.Identity?.IsAuthenticated == true &&
            acceptsHtml &&
            !context.Request.Path.StartsWithSegments("/api") &&
            !IsPaymentJsonAction(context))
        {
            context.Response.Redirect(context.Request.PathBase + "/Home/AccessDenied");
            return Task.CompletedTask;
        }

        return _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }

    private static bool IsPaymentJsonAction(HttpContext context)
    {
        var route = context.Request.RouteValues;
        if (!string.Equals(route["controller"]?.ToString(), "Payments",
                StringComparison.OrdinalIgnoreCase))
            return false;

        var action = route["action"]?.ToString();
        return string.Equals(action, "EligibleProgressPayments", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(action, "PreviewAllocation", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(action, "Totals", StringComparison.OrdinalIgnoreCase);
    }
}
