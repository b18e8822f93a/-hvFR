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
        var filePath = Path.Combine(_environment.ContentRootPath, "App_Data", "answers.json");
        using var fileStream = System.IO.File.OpenRead(filePath);
        var data = JsonSerializer.Deserialize<AnswersViewModel[]>(fileStream, JsonOptions);

        if (data is null)
        {
            throw new JsonException($"The JSON file '{filePath}' does not contain an answer object.");
        }

        return View(data[0]);
    }
}
