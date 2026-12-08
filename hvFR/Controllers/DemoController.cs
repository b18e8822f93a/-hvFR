using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MvcHv.Models;

namespace MvcHv.Controllers;

public class DemoController : Controller
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IWebHostEnvironment _environment;

    public DemoController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public IActionResult Index()
    {
        var filePath = Path.Combine(_environment.ContentRootPath, "App_Data", "dummy.json");
        using var fileStream = System.IO.File.OpenRead(filePath);
        var data = JsonSerializer.Deserialize<DemoDataViewModel>(fileStream, JsonOptions);

        if (data is null)
        {
            throw new JsonException($"The JSON file '{filePath}' does not contain a data object.");
        }

        return View(data);
    }
}
