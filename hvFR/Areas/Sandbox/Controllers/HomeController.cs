using Microsoft.AspNetCore.Mvc;

namespace MvcHv.Areas.Sandbox.Controllers;

[Area("Sandbox")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
