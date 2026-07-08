namespace GuardrailsService.Models;

/// <summary>Incoming request body for both /check/input and /check/output.</summary>
public sealed record CheckRequest(string Text);

/// <summary>
/// Result returned by both endpoints.
/// Mirrors the Python response: { passed, reason, safe_text }.
/// </summary>
public sealed record GuardrailResult(bool Passed, string Reason, string SafeText);

/// <summary>Raw JSON that the LLM is instructed to return.</summary>
internal sealed record LlmGuardrailResponse(bool Passed, string Reason, string SafeText);
