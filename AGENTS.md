# Agent guidance

- keep answers brief
- low ceremony please
- no need for checking tests unless specified
- use poco if possible and then extension methods of static modules, in a more functional style
- simplicity and readability are most important
- avoid async unless absolutely required or ask about it

## Project conventions

- This is a .NET 10 ASP.NET Core MVC application. Keep request handling in controllers, typed data in `Models`, and presentation in the matching Razor views under `Views`.
- Keep browser-served assets in `wwwroot`. JSON data files used by the app belong in `App_Data`; read them using `IWebHostEnvironment.ContentRootPath` and deserialize into typed models.
- Preserve the `App_Data\**\*.json` content settings in `MvcHv.csproj` so JSON files are copied to build and publish output.
- Make outbound backend requests through the named `BackendApi` `HttpClient`. Configure its base URL with `BackendApi:BaseUrl` (or the `BackendApi__BaseUrl` environment variable).
- Make OpenAI requests through the named `OpenAi` `HttpClient`. Configure the key with `OpenAi:ApiKey` (or `OpenAi__ApiKey` / `OPENAI_API_KEY`) and the follow-up model with `OpenAi:FollowUpModel`.
- Bootstrap is vendored in `wwwroot/lib/bootstrap` (the `lib/` ignore rule is overridden for it); there is no jQuery.
- Do not commit credentials or secrets. Use environment-specific configuration for sensitive values.

## Common commands

Run these from the repository root:

```sh
dotnet build MvcHv
dotnet run --project MvcHv
```
