# GuardrailsService

ASP.NET Core 8 port of `services/guardrails_service` from
[davidmovsisian/FinalProject](https://github.com/davidmovsisian/FinalProject).

Provides content safety validation for real estate listing inputs and AI-generated
outputs using **GPT-4o-mini** via **Microsoft.Extensions.AI**.

---

## Port mapping

| Original (Python/FastAPI) | This service (ASP.NET Core) |
|---------------------------|-----------------------------|
| `POST /check/input`       | `POST /check/input`         |
| `POST /check/output`      | `POST /check/output`        |
| `GET /health`             | `GET /health`               |
| Port `8003`               | Port `8003`                 |

Request/response shapes are identical — the orchestrator can call either
the Python or .NET version without changes.

---

## API

### `POST /check/input`
Validates a property listing before storage or processing.

**Request**
```json
{ "text": "3-bedroom apartment in Tel Aviv, 85 sqm, asking 2,500,000 NIS." }
```

**Response (pass)**
```json
{
  "passed": true,
  "reason": "",
  "safText": "3-bedroom apartment in Tel Aviv, 85 sqm, asking 2,500,000 NIS."
}
```

**Response (fail)**
```json
{
  "passed": false,
  "reason": "Listing contains fabricated certification.",
  "safeText": ""
}
```

### `POST /check/output`
Validates an AI-generated response before it is shown to the user.
Same request/response shape as `/check/input`.

---

## Running locally

```bash
# 1. Set your API key
export OPENAI_API_KEY=sk-...

# 2. Run
dotnet run --project src/GuardrailsService

# Swagger UI → http://localhost:8003/swagger
# Health     → http://localhost:8003/health
```

## Running with Docker

```bash
docker build -t guardrails-service ./src/GuardrailsService
docker run -p 8003:8003 -e OPENAI_API_KEY=sk-... guardrails-service
```

---

## Architecture

```
POST /check/input
      │
      ▼
GuardrailsChecker.CheckInputAsync()
      │
      │  IChatClient (Microsoft.Extensions.AI)
      │  ├── UseLogging middleware
      │  ├── UseOpenTelemetry middleware
      │  └── OpenAI GPT-4o-mini (concrete transport)
      │
      ▼
Parse JSON from LLM → GuardrailResult
      │
      ▼
HTTP 200 { passed, reason, safeText }
```

### Why Microsoft.Extensions.AI?

`IChatClient` is the only interface `GuardrailsChecker` depends on.
Swapping GPT-4o-mini for Azure OpenAI, Ollama, or any other provider
requires changing only the DI registration in `Program.cs` — zero
changes to business logic.

The middleware pipeline (`UseLogging`, `UseOpenTelemetry`) adds
cross-cutting concerns once, at composition root, without touching
`GuardrailsChecker`.
