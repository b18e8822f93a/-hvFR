using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MvcHv.Models;

namespace MvcHv.Areas.Portal.Controllers;

[Area("Portal")]
public class SearchController : PortalController
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SearchController> _logger;

    public SearchController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<SearchController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> VectorStoreQuery([FromBody] SearchApiRequest request)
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
            var error = await request.Query.ModerationErrorAsync(_environment, client, _logger);
            if (error is not null)
            {
                return BadRequest(new { error });
            }

            var relevanceError = await request.Query.RelevanceErrorAsync(_configuration, client, _logger);
            if (relevanceError is not null)
            {
                return BadRequest(new { error = relevanceError });
            }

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
    public async Task<IActionResult> FollowUpQuestions([FromBody] FollowUpQuestionsRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || request.Chunks.Count == 0)
        {
            return BadRequest(new { error = "A query and at least one excerpt are required." });
        }

        try
        {
            var model = _configuration["OpenAi:FollowUpModel"] ?? "gpt-4.1-mini";
            var client = _httpClientFactory.CreateClient("OpenAi");
            var response = await client.PostAsJsonAsync("v1/chat/completions", request.ToChatRequest(model));
            response.EnsureSuccessStatusCode();
            var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>();

            return Json(completion.ToFollowUpQuestions());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            _logger.LogError(exception, "OpenAI follow-up questions request failed.");
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "The follow-up questions request failed." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Query([FromBody] SearchApiRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || request.TopK < 1)
        {
            return BadRequest(new { error = "A query is required and TopK must be at least 1." });
        }

        try
        {
            var client = _httpClientFactory.CreateClient("BackendApi");
            var response = await client.PostAsJsonAsync("api/openai/vector-store/search", new
            {
                query = request.Query,
                top_k = request.TopK
            });
            response.EnsureSuccessStatusCode();
            var answer = await response.Content.ReadFromJsonAsync<AnswersViewModel>(JsonOptions);

            return Json(answer ?? new AnswersViewModel());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            _logger.LogError(exception, "Backend API request failed.");
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "The backend API request failed. Check that the API is running and configured correctly."
            });
        }
    }
}
