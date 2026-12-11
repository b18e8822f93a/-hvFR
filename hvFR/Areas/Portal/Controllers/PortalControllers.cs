using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MvcHv.Areas.Portal.Models;

namespace MvcHv.Areas.Portal.Controllers;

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