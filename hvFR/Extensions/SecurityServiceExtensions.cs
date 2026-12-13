using Microsoft.AspNetCore.DataProtection;
using MvcHv.Models;

namespace MvcHv.Extensions;

public static class SecurityServiceExtensions
{
    public static IServiceCollection AddPortalSecurity(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var keysPath = Path.Combine(environment.ContentRootPath, "App_Data", "keys");

        // Persist Data Protection keys so portal cookies survive restarts. Point this at shared storage when running multiple instances.
        services.AddDataProtection()
            .SetApplicationName("MvcHv")
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath));

        services.Configure<PortalOptions>(configuration.GetSection("Portal"));

        PortalAuth.Configure(configuration["Portal:UserIdKey"], keysPath);

        services.AddAuthentication("Portal").AddCookie("Portal", o =>
        {
            o.LoginPath = "/Account/Login";
            o.ExpireTimeSpan = TimeSpan.FromHours(8);
            o.SlidingExpiration = false;
            o.Cookie.Name = "Portal.Auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            // The "http" launch profile serves plain HTTP, so only require Secure outside Development.
            o.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

        return services;
    }

    public static WebApplication UseSecurityPipeline(this WebApplication app)
    {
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

        return app;
    }
}
