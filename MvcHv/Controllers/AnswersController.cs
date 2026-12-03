using System.Net.Http.Json;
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

    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly IHttpClientFactory _httpClientFactory;

    public AnswersController(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _environment = environment;
        _httpClientFactory = httpClientFactory;
    }

    public IActionResult Index()
    {
        return View(LoadAnswer());
    }

    public IActionResult SearchDemo()
    {
        return View(LoadAnswer());
    }

    public IActionResult VectorSearch()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> VectorSearchPayload([FromBody] SearchApiRequest request)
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
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "The backend API request failed. Check that the API is running and configured correctly."
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> FollowUpQuestions([FromBody] FollowUpQuestionsRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Query) || string.IsNullOrWhiteSpace(request.Answer))
        {
            return BadRequest(new { error = "A query and an answer are required." });
        }

        try
        {
            var model = _configuration["OpenAi:FollowUpModel"] ?? "gpt-4.1-mini";
            var client = _httpClientFactory.CreateClient("OpenAi");
            var response = await client.PostAsJsonAsync("chat/completions", request.ToChatRequest(model));
            response.EnsureSuccessStatusCode();
            var completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>();

            return Json(completion.ToFollowUpQuestions());
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "The OpenAI request failed. Check that OpenAi:ApiKey is configured."
            });
        }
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
