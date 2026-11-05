using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Virtual_Sweing_Unit_Web_Based.Controllers
{
    [AllowAnonymous]
    public class ErrorController : Controller
    {
        [HttpGet]
        public IActionResult Forbidden(string returnUrl, string message)
        {
            TempData["ToastError"] = string.IsNullOrWhiteSpace(message)
                ? "You are not authorized to perform this action."
                : message;

            // Only allow local redirects — never trust an external returnUrl
            if (string.IsNullOrWhiteSpace(returnUrl) || !Url.IsLocalUrl(returnUrl))
                returnUrl = "/";

            return Redirect(returnUrl);
        }
    }
}