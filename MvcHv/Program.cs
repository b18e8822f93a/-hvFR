using Microsoft.AspNetCore.DataProtection;
using MvcHv.Areas.Portal.Models;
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
// Persist Data Protection keys so portal cookies survive restarts. Point this at shared storage when running multiple instances.
builder.Services.AddDataProtection()
    .SetApplicationName("MvcHv")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));
PortalAuth.Configure(
    builder.Configuration["Portal:UserIdKey"],
    Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys"));
builder.Services.AddAuthentication("Portal").AddCookie("Portal", o =>
{
    o.LoginPath = "/Portal/Account/Login";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = false;
    o.Cookie.Name = "Portal.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    // The "http" launch profile serves plain HTTP, so only require Secure outside Development.
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});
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

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
