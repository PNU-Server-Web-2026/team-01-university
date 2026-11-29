using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;

namespace UniversityManagement.Api.Features.Courses;

/// <summary>
/// Extension методи для реєстрації сервісів курсів.
/// </summary>
public static class CoursesFeatureExtensions
{
    /// <summary>
    /// Реєструє сервіси для роботи з курсами та output-кеш для списку курсів.
    /// </summary>
    public static IServiceCollection AddCoursesFeature(this IServiceCollection services)
    {
        services.AddSingleton<ICourseService, InMemoryCourseService>();

        // Кеш списку курсів: варіювання за всіма query-параметрами,
        // інвалідація за тегом CoursesController.CacheTag.
        services.AddOutputCache(options =>
        {
            options.AddPolicy(CoursesController.CachePolicyName, policy => policy
                .Expire(TimeSpan.FromMinutes(5))
                .SetVaryByQuery("*")
                .Tag(CoursesController.CacheTag));
        });

        return services;
    }
}
