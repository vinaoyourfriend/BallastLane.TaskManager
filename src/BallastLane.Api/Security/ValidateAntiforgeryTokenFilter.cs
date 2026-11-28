using BallastLane.Api.Errors;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BallastLane.Api.Security;

public sealed class ValidateAntiforgeryTokenFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) ||
            HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method)) return;
        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(ValidationProblems.Create(context.HttpContext,
                new Dictionary<string, string[]>
                {
                    ["csrfToken"] = ["Fetch /api/auth/csrf and send requestToken in the X-CSRF-TOKEN header."]
                }));
        }
    }
}
