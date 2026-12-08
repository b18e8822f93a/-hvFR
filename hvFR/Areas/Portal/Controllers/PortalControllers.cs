using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MvcHv.Areas.Portal.Models;

namespace MvcHv.Areas.Portal.Controllers;

[Area("Portal")]
public class AccountController : Controller
{
    private readonly ILogger<AccountController> _logger;

    private readonly IConfiguration _config;

    private readonly IWebHostEnvironment _env;

    public AccountController(ILogger<AccountController> logger, IConfiguration config, IWebHostEnvironment env)
    {
        _logger = logger;
        _config = config;
        _env = env;
    }

    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel());

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        var email = model.Email.Normalise();
        if (!email.IsNhsEmail())
        {
            return View(new LoginViewModel { Email = model.Email, Error = "Only .nhs email addresses can use the portal." });
        }

        var pin = email.IssuePin();
        if (!_config.SendPin(email, pin))
        {
            if (!_env.IsDevelopment())
            {
                _logger.LogError("Email is not configured; cannot send sign-in PIN.");
                return View(new LoginViewModel { Email = model.Email, Error = "Sign-in is temporarily unavailable." });
            }
            _logger.LogWarning("Development only: email not configured; sign-in PIN is {Pin}", pin);
        }
        return View("Verify", new VerifyViewModel { Email = email });
    }

    [HttpPost]
    public IActionResult Verify(VerifyViewModel model)
    {
        var email = model.Email.Normalise();
        if (!email.IsNhsEmail() || !email.CheckPin(model.Pin))
        {
            return View(new VerifyViewModel { Email = email, Error = "Invalid or expired PIN." });
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, email.UserId())], "Portal");
        HttpContext.SignInAsync("Portal", new ClaimsPrincipal(identity)).GetAwaiter().GetResult();
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = "Portal")]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.SignOutAsync("Portal").GetAwaiter().GetResult();
        return RedirectToAction("Login");
    }
}

public class PortalAuditAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var action = $"{context.RouteData.Values["controller"]}/{context.RouteData.Values["action"]}";
        var env = context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<PortalAuditAttribute>>();

        new AuditEntry { TimeUtc = DateTime.UtcNow,         UserId = userId, Action = action }.Record(env.ContentRootPath);
                logger.LogInformation("Portal user {UserId} called {Action}", userId, action);
    }
}

[Area("Portal")]
[Authorize(AuthenticationSchemes = "Portal")]
[PortalAudit]
public abstract class PortalController : Controller { }

public class HomeController : PortalController
{
    public IActionResult Index() => View();
}
