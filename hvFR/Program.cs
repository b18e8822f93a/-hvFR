using MvcHv.Extensions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.File(
        Path.Combine(builder.Environment.ContentRootPath, "logs", "mvc-.log"),
        rollingInterval: RollingInterval.Day));

var logFolder = builder.Environment.IsDevelopment()
    ? Path.Combine(builder.Environment.ContentRootPath, "logs")
    : Path.Combine(Environment.GetEnvironmentVariable("HOME")!, "LogFiles");

builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.File(
        Path.Combine(logFolder, "mvc-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 90));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddPortalSecurity(builder.Configuration, builder.Environment);


builder.Services.AddHttpClient("OpenAi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["OpenAi:BaseUrl"] ?? "https://api.openai.com/");
    var apiKey = builder.Configuration["OpenAi:ApiKey"] ?? builder.Configuration["OPENAI_API_KEY"];
    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
    }
});

var app = builder.Build();

app.Logger.LogInformation(
    "Application starting in {Environment} environment",
    app.Environment.EnvironmentName);

// Configure the HTTP request pipeline.
app.UseSerilogRequestLogging();
app.UseSecurityPipeline();

app.MapStaticAssets();


if (app.Environment.IsDevelopment())
{
    app.MapAreaControllerRoute(
        name: "sandbox",
        areaName: "Sandbox",
        pattern: "Sandbox/{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
