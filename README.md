# RealEstateAI — ASP.NET Core Port

.NET 8 rewrite of [davidmovsisian/FinalProject](https://github.com/davidmovsisian/FinalProject),
a real estate AI platform originally built with Python/FastAPI and n8n.

## Solution structure

```
RealEstateAI/
├── RealEstateAI.sln
└── src/
    ├── GuardrailsService/     ✅ Complete  — GPT-4o-mini safety checks (port 8003)
    ├── AssistantService/      🔜 Next      — LLamaSharp + Gemini + routing (port 8001)
    ├── RagService/            🔜 Planned   — ChromaDB + MiniLM embeddings (port 8000)
    ├── ImageAnalyzerService/  🔜 Planned   — PyTorch sidecar proxy (port 8002)
    └── OrchestratorService/   🔜 Planned   — Replaces n8n workflow (port 5678)
```

## Key library choices

| Concern              | Library                          | Why                                          |
|----------------------|----------------------------------|----------------------------------------------|
| AI client abstraction| `Microsoft.Extensions.AI`        | Provider-agnostic, DI-native, middleware pipeline |
| OpenAI provider      | `Microsoft.Extensions.AI.OpenAI` | Official adapter for GPT-4o-mini             |
| Local LLM (next)     | `LLamaSharp`                     | GGUF model inference, has ME.AI IChatClient adapter |
| Embeddings (next)    | `Microsoft.Extensions.AI` + `SmartComponents` | IEmbeddingGenerator abstraction |
| Vector DB (next)     | `ChromaDB.Client`                | HTTP client for the existing ChromaDB container |

## Services vs. original

| Service             | Original                       | .NET equivalent             |
|---------------------|--------------------------------|-----------------------------|
| `guardrails_service`| FastAPI + OpenAI SDK (Python)  | ASP.NET Core + ME.AI.OpenAI |
| `assistant_service` | FastAPI + llama-cpp-python + LangGraph | ASP.NET Core + LLamaSharp + custom graph |
| `rag_service`       | FastAPI + ChromaDB + sentence-transformers | ASP.NET Core + ME.AI IEmbeddingGenerator |
| `image_analyzer`    | FastAPI + PyTorch ResNet-50    | Keep as Python sidecar; proxy via HttpClient |
| n8n orchestration   | n8n visual workflow            | ASP.NET Core OrchestratorService |
