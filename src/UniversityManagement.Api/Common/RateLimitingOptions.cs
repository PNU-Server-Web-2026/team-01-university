using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.Api.Common;

/// <summary>
/// Налаштування rate limiting (fixed window, партиціонування за IP).
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    /// <summary>Назва політики, яку застосовують контролери через [EnableRateLimiting].</summary>
    public const string PolicyName = "fixed-window-by-ip";

    /// <summary>Максимальна кількість запитів у вікні для одного IP.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "PermitLimit must be at least 1.")]
    public int PermitLimit { get; init; } = 100;

    /// <summary>Тривалість вікна фіксованого ліміту, секунд.</summary>
    [Range(1, 3600, ErrorMessage = "WindowSeconds must be between 1 and 3600.")]
    public int WindowSeconds { get; init; } = 60;
}
