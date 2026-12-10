using Microsoft.AspNetCore.Mvc;
using MvcHv.Models;
using System.Text.Json;
namespace MvcHv.Areas.Sandbox.Controllers;

[Area("Sandbox")]
public class HomeController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IHttpClientFactory httpClientFactory,
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<HomeController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _environment = environment;
        _configuration = configuration;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult TestRelevance()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> TestRelevance([FromBody] SearchApiRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query))
        {
            return BadRequest(new { error = "A query is required." });
        }

        try
        {
            var error = await request.Query.RelevanceErrorAsync(
                _configuration, _httpClientFactory.CreateClient("OpenAi"), _logger);
            if (error is not null)
            {
                return BadRequest(new { error });
            }

            return Json(new { relevant = true });
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            _logger.LogError(exception, "OpenAI relevance check failed.");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The relevance check failed." });
        }
    }

    [HttpGet]
    public IActionResult TestModeration()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> TestModeration([FromBody] SearchApiRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || request.TopK < 1)
        {
            return BadRequest(new { error = "A query is required and TopK must be at least 1." });
        }

        try
        {
            var error = await request.Query.ModerationErrorAsync(
                _environment, _httpClientFactory.CreateClient("OpenAi"), _logger);
            if (error is not null)
            {
                return BadRequest(new { error });
            }

        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            throw ;
        }

         return Json( new { });
    }
}
