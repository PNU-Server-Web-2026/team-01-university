using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UniversityManagement.Api.Common;

namespace UniversityManagement.Api.Features.Ping;

/// <summary>
/// Найпростіший ендпоінт для перевірки, що API запущене.
/// </summary>
[ApiController]
[Route("api/ping")]
[EnableRateLimiting(RateLimitingOptions.PolicyName)]
public class PingController : ControllerBase
{
    /// <summary>
    /// GET /api/ping — повертає "pong" і поточний час UTC.
    /// </summary>
    [HttpGet]
    public IActionResult Get() => Ok(new { message = "pong", utc = DateTime.UtcNow });
}
