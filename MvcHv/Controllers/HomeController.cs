using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MvcHv.Models;

namespace MvcHv.Controllers;

public class HomeController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWebHostEnvironment _environment;

    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IHttpClientFactory httpClientFactory,
        IWebHostEnvironment environment,
        ILogger<HomeController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _environment = environment;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> TestPayload()
    {
        try
        {
            var client = _httpClientFactory.CreateClient("BackendApi");
            var payload = await client.GetFromJsonAsync<TestApiResponse>("api/test");

            return Json(payload ?? new TestApiResponse());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return BackendUnavailable();
        }
    }

    [HttpPost]
    public async Task<IActionResult> TestPayloadWithInput([FromBody] TestApiRequest request)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("BackendApi");
            var response = await client.PostAsJsonAsync("api/testPost", new { x = request.X });
            response.EnsureSuccessStatusCode();
            var payload = await response.Content.ReadFromJsonAsync<TestApiResponse>();

            return Json(payload ?? new TestApiResponse());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return BackendUnavailable();
        }
    }

    [HttpPost]
    public async Task<IActionResult> SearchPayload([FromBody] SearchApiRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || request.TopK < 1)
        {
            return BadRequest(new { error = "A query is required and TopK must be at least 1." });
        }

        var badWordsPath = Path.Combine(_environment.ContentRootPath, "App_Data", "badwords.json");
        var badWords = JsonSerializer.Deserialize<string[]>(await System.IO.File.ReadAllTextAsync(badWordsPath)) ?? [];
        if (request.Query.ContainsBadWord(badWords))
        {
            return BadRequest(new { error = "The query contains inappropriate language." });
        }

        try
        {
            var moderation = await _httpClientFactory.CreateClient("OpenAi")
                .PostAsJsonAsync("v1/moderations", new { model = "omni-moderation-latest", input = request.Query });
            moderation.EnsureSuccessStatusCode();
            var moderationResult = await moderation.Content.ReadFromJsonAsync<ModerationResponse>();
            var flagged = moderationResult?.Results.Any(r => r.Flagged) == true;
            var flaggedCategories = moderationResult?.Results
                .SelectMany(r => r.Categories)
                .Where(c => c.Value)
                .Select(c => c.Key)
                .Distinct()
                .ToArray() ?? [];
            _logger.LogInformation(
                "Moderation result: Flagged={Flagged}, Categories={Categories}",
                flagged,
                string.Join(", ", flaggedCategories));

            if (flagged)
            {
                return BadRequest(new { error = "The query was flagged by content moderation." });
            }

            var client = _httpClientFactory.CreateClient("BackendApi");
            var response = await client.PostAsJsonAsync("api/search", new
            {
                query = request.Query,
                top_k = request.TopK
            });
            response.EnsureSuccessStatusCode();
            var payload = await response.Content.ReadFromJsonAsync<object>();

            return Json(payload ?? new { });
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return BackendUnavailable();
        }
    }

    private ObjectResult BackendUnavailable()
    {
        return StatusCode(StatusCodes.Status502BadGateway, new
        {
            error = "The backend API request failed. Check that the API is running and configured correctly."
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
