# Instructions 

- Ignore DANIEL.md

# -hvFR

An ASP.NET Core MVC page for exercising a separate JSON API.

I have two projects one for testing out functionality and ASPNET MVC : MvcHV
And one for production : hvFR

## Run locally

The project targets .NET 11. Start the MVC app from the repository root:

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

In the `hvFR` project, authenticated portal users can also call
`POST /Portal/Search/Ask` with `{"question":"..."}`, or use the Ask Documents
page at `/Portal/Search/AskIndex`. It uses the OpenAI
Responses API with file search, limited to five results with `geography`
equal to `England`, and returns an `AnswersViewModel` containing the answer,
file citations and retrieved chunks. `savedAt` is the OpenAI response creation
time; the endpoint does not save the answer locally. Set `OpenAi:Model` (or
`OpenAi__Model`) to override the default `gpt-4.1`. The endpoint applies the
same moderation and relevance checks as direct vector search.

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

## Security

Here is how sign-in works now, step by step.

1. You enter your email

The app checks that it ends in .nhs. If not, it rejects it. To allow other
email domains (for example to test the live site), set `Portal:RequireNhsEmail`
to `false`, or `Portal__RequireNhsEmail=false` as an environment variable or
Azure App Service app setting. The default is `true`; remove the override when
testing is finished.
It makes a random 6-digit PIN and keeps it in memory for 10 minutes.
The PIN is filed under a scrambled version of your email (the "user id"), not the email itself.
2. The PIN is delivered

If Azure Email is configured, the PIN is emailed to you.
If not, and you're running locally in Development, the PIN is written to the console and log file. In any other environment, sign-in is refused.
3. You enter the PIN

The app scrambles your email the same way and looks up the PIN.
You get 5 attempts. After that, or after 10 minutes, the PIN is thrown away.
A correct PIN is deleted straight away, so it can't be used twice.
4. You're signed in

The app gives your browser a cookie called Portal.Auth. It holds only your scrambled user id.
It's encrypted and signed with the keys in App_Data\keys, so nobody can read or fake it. It lasts 8 hours.
5. Using the portal

Your browser sends the cookie on every request.
The app checks it, and if it's valid, lets you in. If not, it sends you back to the login page.
The Vector Search page and its search endpoints require sign-in too.
Each action is recorded in the audit file with your user id, the time and the action, but not your email.
6. Logout

Use the Log out button in the portal sidebar. The cookie is deleted and you are returned to sign-in. The server keeps no session, so there's nothing else to clean up.
The secrets

The encryption keys in App_Data\keys (like the file you have open) protect the cookie. Anyone who gets them could forge a login, so keep them private.
The scrambling uses a separate secret. That's Portal:UserIdKey, or user-id.key in the same folder if you haven't set it. It keeps user ids consistent, and it's what stops someone working out an email from an id.
Only the keys let someone in, so the main security concern is keeping the key files private.

# logging

https://app-healthvisitor-prod-htgjb6adgqese5ds.scm.ukwest-01.azurewebsites.net/DebugConsole