using FitEdu.Application.Common;
using FitEdu.Shared.Resources.Messages;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace FitEdu.Web.Extensions;

/// <summary>
/// Refuses an action with 403 while an admin is logged in as the member (the session carries
/// <see cref="UserClaimsBuilder.ImpersonatedByClaim"/>). For actions only the member may take: reading out
/// all their personal data, changing their password, erasing their account, buying and
/// cancelling a plan, or answering a self-assessment and
/// giving or withdrawing the consent for its answers.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class NotWhileImpersonatingAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!context.HttpContext.User.HasClaim(claim => claim.Type == UserClaimsBuilder.ImpersonatedByClaim))
            return;

        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateProblemDetails(context.HttpContext, StatusCodes.Status403Forbidden, detail: ErrorMessagesRes.NotWhileImpersonating);
        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status403Forbidden };
    }
}
