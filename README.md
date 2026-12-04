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
  (used by the Vector Search page in the Portal area at `/Portal`)

The Vector Search page in the Portal area also suggests three related questions
after each search. `POST /Portal/Search/FollowUpQuestions` sends the query and
the retrieved chunks (and an answer, when provided) to the OpenAI chat
completions API and returns `{"questions": [...]}`. It uses the same OpenAI key
as the direct vector store search below. The model defaults to `gpt-4.1-mini`;
override it with `OpenAi:FollowUpModel`. If the request fails, the suggestions
are simply not shown.

Search requests require a non-empty query and a `top_k` value of at least 1.
Backend connection, HTTP, or JSON-response failures are reported to the page
as a `502 Bad Gateway` response.

## Direct vector store search

`POST /Portal/Search/VectorStoreQuery` searches OpenAI directly and returns the
raw JSON response. Configure the API key with `OpenAi__ApiKey` or
`OPENAI_API_KEY`, and the vector store ID with `OpenAi__VectorStoreId` or
`VECTOR_STORE_ID`. Keep the API key out of source control.

For example, send:

```json
{"query":"When should the postnatal home visit take place?","topK":5,"geography":"England"}
```

`topK` defaults to 5 and must be between 1 and 50. Omit `geography` or set it
to null to search all geographies; otherwise it is an exact, case-sensitive
file-attribute filter. This endpoint is separate

## Logging

Serilog writes application and HTTP request logs to `MvcHv/logs/mvc-YYYYMMDD.log`,
rolling daily and retaining the most recent 31 files by default. Configure minimum
log levels in the `Serilog:MinimumLevel` section of `MvcHv/appsettings.json`.

## Build

```sh
dotnet build MvcHv
```