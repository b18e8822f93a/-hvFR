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

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddPortalSecurity(builder.Configuration, builder.Environment);
builder.Services.AddHttpClient("BackendApi", client =>
{
    var baseUrl = builder.Configuration["BackendApi:BaseUrl"] ?? "http://127.0.0.1:5000/";
    client.BaseAddress = new Uri(baseUrl);
});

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

// Configure the HTTP request pipeline.
app.UseSerilogRequestLogging();
app.UseSecurityPipeline();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "portal",
    pattern: "Portal/{controller=Home}/{action=Index}/{id?}",
    defaults: new { area = "Portal" })
    .WithStaticAssets();

if (app.Environment.IsDevelopment())
{
    app.MapControllerRoute(
        name: "sandbox",
        pattern: "Sandbox/{controller=Home}/{action=Index}/{id?}",
        defaults: new { area = "Sandbox" })
        .WithStaticAssets();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
