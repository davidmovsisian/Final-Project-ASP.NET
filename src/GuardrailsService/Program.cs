using Microsoft.Extensions.AI;
using OpenAI;
using GuardrailsService.Middleware;
using GuardrailsService.Services;

var builder = WebApplication.CreateBuilder(args);

// Reads OPENAI_API_KEY and GUARDRAILS_LLM_MODEL from environment / appsettings.
var openAiApiKey = builder.Configuration["OPENAI_API_KEY"]
    ?? throw new InvalidOperationException(
        "OPENAI_API_KEY is required. Set it in appsettings.json or as an environment variable.");

var modelId = builder.Configuration["GUARDRAILS_LLM_MODEL"] ?? "gpt-4o-mini";
builder.Services.AddChatClient(
    new OpenAIClient(openAiApiKey)
        .GetChatClient(modelId)
        .AsIChatClient())          // adapter: OpenAI SDK → IChatClient
    .UseLogging()                         // ME.AI middleware: logs every LLM call
    .UseOpenTelemetry();                  // ME.AI middleware: OpenTelemetry traces

builder.Services.AddScoped<GuardrailsChecker>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Guardrails Service",
        Version = "v1",
        Description = "Content safety validation for real estate listing inputs and AI outputs." 
    });
});

// CORS — allow the Gradio WebUI and orchestrator to call this service
builder.Services.AddCors(opts => opts.AddDefaultPolicy(policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Guardrails Service v1"));
}

app.MapControllers();

app.Run();
