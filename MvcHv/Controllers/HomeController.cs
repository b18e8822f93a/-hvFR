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
            return BackendUnavailable();
        }

         return Json( new { });
    }

    [HttpPost]
    public async Task<IActionResult> SearchPayload([FromBody] SearchApiRequest request)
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
