# -hvFR

An ASP.NET Core MVC page for exercising a separate JSON API.

## Run locally

The project targets .NET 10. Start the MVC app from the repository root:

```sh
dotnet run --project MvcHv
```

The page calls a backend API at `http://127.0.0.1:5000/` by default. Set the
`BackendApi:BaseUrl` value in `MvcHv/appsettings.json` to the backend's base
URL, or override it with the `BackendApi__BaseUrl` environment variable. Keep
the trailing slash so the relative API paths resolve correctly.

The backend is expected to provide:

- `GET /api/test`
- `POST /api/testPost`, with a JSON `x` value
- `POST /api/search`, with JSON `query` and `top_k` values
- `POST /api/openai/vector-store/search`, with JSON `query` and `top_k` values,
  returning a snake_case answer object shaped like `App_Data/answers.json`
  (used by the Vector Search page)

The Vector Search page also suggests three related questions after each answer.
`POST /Answers/FollowUpQuestions` sends the query, answer and retrieved chunks
to the OpenAI chat completions API and returns `{"questions": [...]}`. Set the
API key with the `OpenAi__ApiKey` environment variable (do not commit it). The
model defaults to `gpt-4.1-mini`; override it with `OpenAi:FollowUpModel`. If
the request fails, the suggestions are simply not shown.

Search requests require a non-empty query and a `top_k` value of at least 1.
Backend connection, HTTP, or JSON-response failures are reported to the page
as a `502 Bad Gateway` response.

## Build

```sh
dotnet build MvcHv
```