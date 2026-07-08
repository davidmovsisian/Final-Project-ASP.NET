using Microsoft.AspNetCore.Mvc;
using GuardrailsService.Models;
using GuardrailsService.Services;

namespace GuardrailsService.Controllers;

[ApiController]
[Route("[controller]")]
public class GuardrailsController : ControllerBase
{
    private readonly GuardrailsChecker _checker;

    public GuardrailsController(GuardrailsChecker checker)
    {
        _checker = checker;
    }

    /// <summary>
    /// Health check endpoint - confirms the service is running.
    /// </summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult HealthCheck()
    {
        return Ok(new { status = "healthy", service = "guardrails" });
    }

    /// <summary>
    /// Validates a listing before it is stored or processed.
    /// </summary>
    [HttpPost("/check/input")]
    public async Task<GuardrailResult> CheckInput(CheckRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return new GuardrailResult(false, "text field is required and must not be empty.", string.Empty);

        var result = await _checker.CheckInputAsync(request.Text, ct);
        return result;
    }

    /// <summary>
    /// Validates an AI-generated response before it is delivered to the user.
    /// </summary>
    [HttpPost("/check/output")]
    public async Task<GuardrailResult> CheckOutput(CheckRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return new GuardrailResult(false, "text field is required and must not be empty.", string.Empty); ;

        var result = await _checker.CheckOutputAsync(request.Text, ct);
        return result;
    }
}
