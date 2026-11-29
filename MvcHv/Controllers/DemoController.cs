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

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var filePath = Path.Combine(_environment.ContentRootPath, "App_Data", "dummy.json");
        await using var fileStream = System.IO.File.OpenRead(filePath);
        var data = await JsonSerializer.DeserializeAsync<DemoDataViewModel>(
            fileStream,
            JsonOptions,
            cancellationToken);

        if (data is null)
        {
            throw new JsonException($"The JSON file '{filePath}' does not contain a data object.");
        }

        return View(data);
    }
}
