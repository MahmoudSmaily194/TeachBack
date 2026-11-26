# TeachBack Backend

ASP.NET Core 10 Minimal API for TeachBack: upload a lecture PDF, pick a topic, and explain it to Lina (an AI study buddy).
The backend evaluates your understanding and produces a Gap Report. All data is in memory and disappears on shutdown.

## Run
1. `cd TeachBack`
2. `dotnet user-secrets set "Anthropic:ApiKey" "<your key>"`
3. `dotnet run --launch-profile https`
4. Open https://localhost:7080/scalar for the API reference.

No API key or internet? Call `POST /api/demo/session`, or set `Demo:Enabled` to `true` to replay sample AI responses for everything.

## Configuration (appsettings.json)
Sections: `Llm`, `Anthropic` (model names), `Limits`, `Pdf`, `Demo`, `Cors`, `RateLimiting`.
Never put the API key in a committed file. Use User Secrets or the environment variable `Anthropic__ApiKey`.

## Main flow
1. `POST /api/documents` (multipart field `file`)
2. `GET /api/documents/{id}/topics`
3. `POST /api/sessions` `{ documentId, topicId, mode }`
4. `POST /api/sessions/{id}/messages` `{ clientMessageId, text }`
5. `POST /api/sessions/{id}/hint`, `/next-concept`, `/pause`, `/resume`
6. `POST /api/sessions/{id}/end`, then `GET /api/sessions/{id}/report`

Errors always look like `{ "error": { "code", "message", "requestId" } }`.

## Privacy
Lecture text and student explanations are sent to the configured external AI provider.
Show this notice in the frontend before upload. Use only fictional or public material for demos.
Logs never contain lecture text, student explanations, prompts or API keys.

## Swapping providers
Implement `ILlmClient` in `Infrastructure/Llm/<Provider>/` and add a case in `AddTeachBackServices`.