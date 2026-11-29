using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MvcHv.Models;

namespace MvcHv.Controllers;

public class AnswersController : Controller
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly IWebHostEnvironment _environment;

    public AnswersController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public IActionResult Index()
    {
        return View(LoadAnswer());
    }

    public IActionResult SearchDemo()
    {
        return View(LoadAnswer());
    }

    private AnswersViewModel LoadAnswer()
    {
        var filePath = Path.Combine(_environment.ContentRootPath, "App_Data", "answers.json");
        using var fileStream = System.IO.File.OpenRead(filePath);
        var data = JsonSerializer.Deserialize<AnswersViewModel[]>(fileStream, JsonOptions);

        if (data is null || data.Length == 0)
        {
            throw new JsonException($"The JSON file '{filePath}' does not contain any answer records.");
        }

        return data[0];
    }
}
