//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Filters;
//using Virtual_Sweing_Unit_Web_Based.Helpers;

//namespace Virtual_Sweing_Unit_Web_Based.Authorization
//{
//    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
//    public class HasPermissionAttribute : Attribute, IAsyncAuthorizationFilter
//    {
//        private readonly string _module;
//        private readonly string _operation;

//        public HasPermissionAttribute(string module, string operation)
//        {
//            _module = module;
//            _operation = operation;
//        }

//        public Task OnAuthorizationAsync(AuthorizationFilterContext context)
//        {
//            var httpContext = context.HttpContext;
//            var user = httpContext.User;

//            if (!(user.Identity?.IsAuthenticated ?? false))
//            {
//                context.Result = new ChallengeResult();
//                return Task.CompletedTask;
//            }

//            if (user.IsInRole("Admin"))
//                return Task.CompletedTask;

//            if (!user.HasPermission(_module, _operation))
//            {
//                var message = $"You are not authorized to {_operation} in {_module}.";
//                var referer = httpContext.Request.Headers["Referer"].ToString();
//                var returnUrl = !string.IsNullOrWhiteSpace(referer) ? referer : "/";

//                context.Result = new RedirectToActionResult("Forbidden", "Error", new { returnUrl, message });
//            }

//            return Task.CompletedTask;
//        }
//    }
//}

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Virtual_Sweing_Unit_Web_Based.Helpers;

namespace Virtual_Sweing_Unit_Web_Based.Authorization
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class HasPermissionAttribute : Attribute, IAsyncAuthorizationFilter
    {
        private readonly string _module;
        private readonly string _operation;

        public HasPermissionAttribute(string module, string operation)
        {
            _module = module;
            _operation = operation;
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

            if (!user.HasPermission(_module, _operation))
            {
                var message = $"You are not authorized to {_operation} in {_module}.";

                if (IsAjaxRequest(httpContext.Request))
                {
                    context.Result = new ObjectResult(new { success = false, message })
                    {
                        StatusCode = StatusCodes.Status403Forbidden
                    };
                }
                else
                {
                    var tempDataFactory = httpContext.RequestServices
                        .GetRequiredService<ITempDataDictionaryFactory>();
                    var tempData = tempDataFactory.GetTempData(httpContext);
                    tempData["ToastError"] = message;

                    context.Result = new RedirectResult(ResolveReturnUrl(httpContext));
                }
            }

            return Task.CompletedTask;
        }

        internal static bool IsAjaxRequest(HttpRequest request) 
        {
            if (string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest",
                    StringComparison.OrdinalIgnoreCase))
                return true;

            if (request.Headers["Accept"].ToString()
                    .Contains("application/json", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }


        internal static string ResolveReturnUrl(HttpContext httpContext)
        {
            var referer = httpContext.Request.Headers["Referer"].ToString();
            if (string.IsNullOrWhiteSpace(referer))
                return "/";

            if (Uri.TryCreate(referer, UriKind.Absolute, out var refUri))
            {
                if (!string.Equals(refUri.Host, httpContext.Request.Host.Host, StringComparison.OrdinalIgnoreCase))
                    return "/";

                return refUri.PathAndQuery;
            }

            return referer.StartsWith("/") ? referer : "/";
        }
    }
}