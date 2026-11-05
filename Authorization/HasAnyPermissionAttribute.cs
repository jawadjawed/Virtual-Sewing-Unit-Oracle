using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Virtual_Sweing_Unit_Web_Based.Helpers;

namespace Virtual_Sweing_Unit_Web_Based.Authorization
{
    /// <summary>
    /// Passes if the user has ANY of the listed permissions. Format: "Module:Operation".
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class HasAnyPermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly (string Module, string Operation)[] _permissions;

        public HasAnyPermissionAttribute(params string[] permissions)
        {
            _permissions = permissions
                .Select(p => p.Split(':', 2))
                .Select(parts => (parts[0].Trim(), parts[1].Trim()))
                .ToArray();
        }

        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;
            var user = httpContext.User;

            if (!(user.Identity?.IsAuthenticated ?? false))
            {
                context.Result = new ChallengeResult();
                return Task.CompletedTask;
            }

            if (user.IsInRole("Admin"))
                return Task.CompletedTask;


            var logger = httpContext.RequestServices.GetRequiredService<ILogger<HasAnyPermissionAttribute>>();
            logger.LogWarning("Claims for {User}: {Claims}", user.Identity?.Name,
                string.Join(" | ", user.Claims.Select(c => $"{c.Type}={c.Value}")));


            if (_permissions.Any(p => user.HasPermission(p.Module, p.Operation)))
                return Task.CompletedTask;

            var message = "You are not authorized to access this resource.";

            if (HasPermissionAttribute.IsAjaxRequest(httpContext.Request))
            {
                context.Result = new ObjectResult(new { success = false, message })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
            else
            {
                var tempData = httpContext.RequestServices
                    .GetRequiredService<ITempDataDictionaryFactory>()
                    .GetTempData(httpContext);
                tempData["ToastError"] = message;
                context.Result = new RedirectResult(HasPermissionAttribute.ResolveReturnUrl(httpContext));
            }

            return Task.CompletedTask;
        }
    }
}