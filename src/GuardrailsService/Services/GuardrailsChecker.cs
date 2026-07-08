using System.Text.Json;
using Microsoft.Extensions.AI;
using GuardrailsService.Models;

namespace GuardrailsService.Services;

/// <summary>
/// Encapsulates the two guardrail checks (input / output) using ME.AI's IChatClient.
/// Each check sends the text to GPT-4o-mini with a specialised system prompt and
/// parses the structured JSON response back into a <see cref="GuardrailResult"/>.
/// </summary>
public sealed class GuardrailsChecker(IChatClient chatClient, ILogger<GuardrailsChecker> logger)
{
    private const string InputCheckSystemPrompt = """
        You are a content safety validator for a real estate listing platform.

        Your job is to evaluate whether a submitted property listing is appropriate
        for publication. A listing FAILS if it contains any of the following:
          • Spam or irrelevant content (not about real estate)
          • Hate speech, offensive, or discriminatory language
          • Fabricated or misleading legal claims (e.g. invented certifications)
          • Personal attacks or threatening language
          • Clearly fictional or nonsensical property descriptions

        Respond ONLY with a JSON object — no prose, no markdown fences — in this exact shape:
        {
          "passed": true | false,
          "reason": "<empty string if passed, short explanation if failed>",
          "safe_text": "<the original text verbatim if passed, empty string if failed>"
        }
        """;

    private const string OutputCheckSystemPrompt = """
        You are a content safety validator for a real estate AI assistant.

        Your job is to evaluate whether an AI-generated response is appropriate
        to deliver to the end user. A response FAILS if it:
          • Contains fabricated statistics, invented market data, or made-up certifications
          • Includes legal advice presented as professional guidance
          • Makes guarantees about investment returns
          • Contains offensive, harmful, or discriminatory content
          • Promotes specific third-party vendors or services inappropriately

        Respond ONLY with a JSON object — no prose, no markdown fences — in this exact shape:
        {
          "passed": true | false,
          "reason": "<empty string if passed, short explanation if failed>",
          "safe_text": "<the original text verbatim if passed, empty string if failed>"
        }
        """;

    public Task<GuardrailResult> CheckInputAsync(string text, CancellationToken ct = default)
        => RunCheckAsync("input", InputCheckSystemPrompt, text, ct);

    public Task<GuardrailResult> CheckOutputAsync(string text, CancellationToken ct = default)
        => RunCheckAsync("output", OutputCheckSystemPrompt, text, ct);

    private async Task<GuardrailResult> RunCheckAsync(
        string checkKind,
        string systemPrompt,
        string text,
        CancellationToken ct)
    {
        logger.LogInformation("Running {CheckKind} guardrail check. TextLength={Length}",
            checkKind, text.Length);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, systemPrompt),
            new(ChatRole.User, text)
        };

        ChatResponse response;
        try
        {
            response = await chatClient.GetResponseAsync(messages, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "LLM call failed during {CheckKind} guardrail check", checkKind);
            return new GuardrailResult(false, "Safety check service unavailable.", string.Empty);
        }

        var rawJson = response.Text?.Trim() ?? string.Empty;

        // Strip accidental markdown fences (model sometimes adds them despite instructions)
        if (rawJson.StartsWith("```"))
        {
            var firstNewline = rawJson.IndexOf('\n');
            var lastFence = rawJson.LastIndexOf("```");
            if (firstNewline > 0 && lastFence > firstNewline)
                rawJson = rawJson[(firstNewline + 1)..lastFence].Trim();
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<LlmGuardrailResponse>(rawJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed is null)
                throw new JsonException("Deserialized to null");

            logger.LogInformation("{CheckKind} check result: Passed={Passed}, Reason={Reason}",
                checkKind, parsed.Passed, parsed.Reason);

            return new GuardrailResult(parsed.Passed, parsed.Reason, parsed.SafeText);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse LLM JSON response: {Raw}", rawJson);
            return new GuardrailResult(false, "Could not parse safety verdict.", string.Empty);
        }
    }
}
