//using Microsoft.AspNetCore.Authentication;
//using Microsoft.AspNetCore.Authentication.Cookies;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using System.Security.Claims;
//using Virtual_Sweing_Unit_Web_Based.Models;
//using Virtual_Sweing_Unit_Web_Based.Services;

//public class AccountController : Controller
//{
//    private readonly IAuthService _authService;
//    private readonly IConfiguration _configuration;

//    public AccountController(IAuthService authService, IConfiguration configuration)
//    {
//        _authService = authService;
//        _configuration = configuration;
//    }


//    [HttpGet]
//    public IActionResult Login()
//    {
//        if (User.Identity?.IsAuthenticated == true)
//        {
//            return RedirectToAction("Index", "LineMonitor");
//        }
//        return View();
//    }




//    [HttpPost]
//    [IgnoreAntiforgeryToken]
//    [AllowAnonymous]
//    public async Task<IActionResult> Login(LoginViewModel model)
//    {
//        if (!ModelState.IsValid)
//        {
//            var errors = string.Join(", ", ModelState.Values
//                .SelectMany(v => v.Errors)
//                .Select(e => e.ErrorMessage));
//            return Json(new { success = false, message = errors });
//        }

//        ClaimsPrincipal principal = null;

//        bool useHardcoded = _configuration.GetValue<bool>("Auth:UseHardcodedLogin");

//        if (useHardcoded)
//        {
//            // Admin test user
//            if (model.EmpId == "superuser@luckyknits.com" && model.Password == "Lucky123@")
//            {
//                var claims = new List<Claim>
//            {
//                new Claim(ClaimTypes.NameIdentifier, "ADMIN"),
//                new Claim(ClaimTypes.Name, "Admin User"),
//                new Claim("EmpId", "ADMIN"),
//                new Claim(ClaimTypes.Role, "Admin")
//            };
//                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
//                principal = new ClaimsPrincipal(identity);
//            }
//            // Scanner test user
//            else if (model.EmpId == "SCANNER" && model.Password == "scan123")
//            {
//                var claims = new List<Claim>
//            {
//                new Claim(ClaimTypes.NameIdentifier, "SCANNER"),
//                new Claim(ClaimTypes.Name, "Scanner User"),
//                new Claim("EmpId", "SCANNER"),
//                new Claim(ClaimTypes.Role, "Scanner")
//            };
//                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
//                principal = new ClaimsPrincipal(identity);
//            }
//        }
//        else
//        {
//            // 🔹 Real authentication via AuthService
//            principal = await _authService.SignInAsync(model.EmpId, model.Password);
//        }

//        if (principal == null)
//        {
//            return Json(new { success = false, message = "Invalid employee ID or password, or account inactive." });
//        }

//        // Sign in with cookie
//        await HttpContext.SignInAsync(
//            CookieAuthenticationDefaults.AuthenticationScheme,
//            principal,
//            new AuthenticationProperties
//            {
//                IsPersistent = model.RememberMe,
//                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(100000)
//            });

//        // Redirect based on role (optional)
//        string redirectUrl = principal.IsInRole("Admin")
//            ? Url.Action("Index", "MachineLineStatus")
//            : Url.Action("Index", "MachineLineStatus");

//        return Json(new
//        {
//            success = true,
//            message = "Login successful",
//            redirectUrl = redirectUrl
//        });
//    }
//    [AllowAnonymous]
//    [HttpGet]
//    public IActionResult AccessDenied()
//    {
//        return View();
//    }

//    [HttpPost]
//    public async Task<IActionResult> Logout()
//    {
//        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
//        return RedirectToAction("Login");
//    }
//}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Virtual_Sweing_Unit_Web_Based.Models;
using Virtual_Sweing_Unit_Web_Based.Services;
using Virtual_Sweing_Unit_Web_Based.ViewModels.Changepasswordviewmodel;

public class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _configuration;
    private readonly IPasswordService _passwordService;

    public AccountController(
        IAuthService authService,
        IConfiguration configuration,
        IPasswordService passwordService)
    {
        _authService = authService;
        _configuration = configuration;
        _passwordService = passwordService;
    }

    // ---------------- LOGIN ----------------

    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "LineMonitor");
        }
        return View();
    }
    [Authorize]
    [HttpGet]
    public IActionResult WelcomeScreen()
    {
        return View();
    }


    [HttpPost]
    [IgnoreAntiforgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var errors = string.Join(", ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return Json(new { success = false, message = errors });
        }

        ClaimsPrincipal? principal = null;

        bool useHardcoded = _configuration.GetValue<bool>("Auth:UseHardcodedLogin");

        if (useHardcoded)
        {
            // Admin test user
            if (model.EmpId == "superuser@luckyknits.com" && model.Password == "Lucky123@")
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, "ADMIN"),
                    new Claim(ClaimTypes.Name, "Admin User"),
                    new Claim("EmpId", "ADMIN"),
                    new Claim(ClaimTypes.Role, "Admin")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                principal = new ClaimsPrincipal(identity);
            }
            // Scanner test user
            else if (model.EmpId == "SCANNER" && model.Password == "scan123")
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, "SCANNER"),
                    new Claim(ClaimTypes.Name, "Scanner User"),
                    new Claim("EmpId", "SCANNER"),
                    new Claim(ClaimTypes.Role, "Scanner")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                principal = new ClaimsPrincipal(identity);
            }
        }
        else
        {
            // Real authentication via AuthService
            principal = await _authService.SignInAsync(model.EmpId, model.Password);
        }

        if (principal == null)
        {
            return Json(new { success = false, message = "Invalid employee ID or password, or account inactive." });
        }

      
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe
                    ? DateTimeOffset.UtcNow.AddDays(30)
                    : DateTimeOffset.UtcNow.AddHours(8)
            });

        //string? redirectUrl = Url.Action("Index", "MachineLineStatus");
        string? redirectUrl;

        if (principal.IsInRole("Admin") || principal.IsInRole("Operation"))
        {
            redirectUrl = Url.Action("Index", "MachineLineStatus");
        }
        else
        {
            redirectUrl = Url.Action("WelcomeScreen", "Account");
        }

        return Json(new
        {
            success = true,
            message = "Login successful",
            redirectUrl = redirectUrl
        });
        
    }

    // ---------------- CHANGE PASSWORD ----------------

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Hardcoded test accounts don't exist in the DB, so they can't change password
        if (_configuration.GetValue<bool>("Auth:UseHardcodedLogin"))
        {
            ModelState.AddModelError("", "Password change is disabled while hardcoded login is enabled.");
            return View(model);
        }

        var empId = User.FindFirst("EmpId")?.Value;
        if (string.IsNullOrEmpty(empId))
            return RedirectToAction("Login");

        var (success, message) = await _passwordService.ChangePasswordAsync(
            empId, model.CurrentPassword, model.NewPassword);

        if (!success)
        {
            ModelState.AddModelError("", message);
            return View(model);
        }

        ViewBag.Success = message;
        ModelState.Clear();
        return View(new ChangePasswordViewModel());
    }

    // ---------------- OTHER ----------------

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}