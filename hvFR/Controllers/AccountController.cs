using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using MvcHv.Models;

namespace MvcHv.Controllers;

public class AccountController : Controller
{
    private readonly ILogger<AccountController> _logger;

    private readonly IConfiguration _config;

    private readonly IWebHostEnvironment _env;

    private readonly PortalOptions _options;

    private bool RequireNhsEmail => _options.RequireNhsEmail;

    public AccountController(ILogger<AccountController> logger, IConfiguration config, IWebHostEnvironment env, IOptions<PortalOptions> options)
    {
        _logger = logger;
        _config = config;
        _env = env;
        _options = options.Value;
    }

    [HttpGet]
    public IActionResult Login() => View(new LoginViewModel { RequireNhsEmail = RequireNhsEmail });

    [HttpPost]
    public IActionResult Login(LoginViewModel model)
    {
        var email = model.Email.Normalise();
        var requireNhsEmail = RequireNhsEmail;
        if (email.IndexOf('@') <= 0 || (requireNhsEmail && !email.IsNhsEmail()))
        {
            return View(new LoginViewModel
            {
                Email = model.Email,
                RequireNhsEmail = requireNhsEmail,
                Error = requireNhsEmail ? "Only .nhs email addresses can use the portal." : "Enter a valid email address."
            });
        }

        _logger.LogInformation("PIN requested for email domain {EmailDomain}", email.EmailDomain());
        var pin = email.IssuePin();
        if (!_config.SendPin(email, pin))
        {
            if (!_env.IsDevelopment())
            {
                _logger.LogError("Email is not configured; cannot send sign-in PIN.");
                return View(new LoginViewModel { Email = model.Email, RequireNhsEmail = requireNhsEmail, Error = "Sign-in is temporarily unavailable." });
            }
            _logger.LogWarning("Development only: email not configured; sign-in PIN is {Pin}", pin);
        }
        return View("Verify", new VerifyViewModel { Email = email });
    }

    [HttpPost]
    public IActionResult Verify(VerifyViewModel model)
    {
        var email = model.Email.Normalise();
        if (email.IndexOf('@') <= 0 || (RequireNhsEmail && !email.IsNhsEmail()) || !email.CheckPin(model.Pin))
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
