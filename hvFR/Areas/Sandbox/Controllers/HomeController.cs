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

    [HttpGet]
    public IActionResult Search()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Search([FromBody] SearchApiRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || request.TopK is < 1 or > 50)
        {
            return BadRequest(new { error = "A query is required and TopK must be between 1 and 50." });
        }

        var vectorStoreId = _configuration["OpenAi:VectorStoreId"] ?? _configuration["VECTOR_STORE_ID"];
        var client = _httpClientFactory.CreateClient("OpenAi");
        if (string.IsNullOrWhiteSpace(vectorStoreId) ||
            string.IsNullOrWhiteSpace(client.DefaultRequestHeaders.Authorization?.Parameter))
        {
            _logger.LogError("OpenAI API key or vector store ID is not configured.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                error = "OpenAI API key or vector store ID is not configured."
            });
        }

        var body = new Dictionary<string, object>
        {
            ["query"] = request.Query,
            ["max_num_results"] = request.TopK
        };
        if (!string.IsNullOrEmpty(request.Geography))
        {
            body["filters"] = new { type = "eq", key = "geography", value = request.Geography };
        }

        try
        {
            using var response = await client.PostAsJsonAsync(
                $"v1/vector_stores/{Uri.EscapeDataString(vectorStoreId)}/search", body);
            response.EnsureSuccessStatusCode();
            var responseContent = await response.Content.ReadAsStringAsync();
            _logger.LogInformation("OpenAI API Response: {response}", responseContent);
            using var results = JsonDocument.Parse(responseContent);
            return Json(results.RootElement.Clone());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            _logger.LogError(exception, "OpenAI vector store search failed.");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "OpenAI vector store search failed." });
        }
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
