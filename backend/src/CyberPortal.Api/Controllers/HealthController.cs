using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CyberPortal.Api.Controllers;

public sealed class HealthController(
    IDbHealthService dbHealthService,
    IHostEnvironment environment) : BaseApiController
{
    /// <summary>Checks whether the API host is alive and responsive.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public IActionResult GetHealth()
    {
        return Ok(ApiResponse<object>.Ok(new
        {
            status = "Healthy",
            service = "CyberPortal.Api",
            version = "v1",
            environment = environment.EnvironmentName,
            utcTime = DateTimeOffset.UtcNow
        }, "API is running."));
    }

    /// <summary>Verifies live connectivity to PostgreSQL (Supabase) without exposing credentials.</summary>
    [HttpGet("db")]
    [ProducesResponseType(typeof(ApiResponse<DbHealthStatus>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<DbHealthStatus>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetDatabaseHealth(CancellationToken cancellationToken)
    {
        var status = await dbHealthService.CheckAsync(cancellationToken);
        if (!status.IsConnected)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ApiResponse<DbHealthStatus>(
                    Success: false,
                    Message: "Database connection check failed.",
                    Data: status,
                    TraceId: HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<DbHealthStatus>.Ok(status, "Connected to PostgreSQL successfully."));
    }
}
