using System.Globalization;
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
        services.AddSingleton<CoursesCacheGeneration>();

        // Кеш списку курсів: варіювання за всіма query-параметрами та поколінням кешу,
        // інвалідація за тегом CoursesController.CacheTag.
        // Покоління в ключі гарантує, що після інвалідації запити не читатимуть
        // відповідь, яку паралельний GET міг записати вже після EvictByTagAsync.
        services.AddOutputCache(options =>
        {
            options.AddPolicy(CoursesController.CachePolicyName, policy => policy
                .Expire(TimeSpan.FromMinutes(5))
                .SetVaryByQuery("*")
                .VaryByValue(context => new KeyValuePair<string, string>(
                    "generation",
                    context.RequestServices.GetRequiredService<CoursesCacheGeneration>()
                        .Current.ToString(CultureInfo.InvariantCulture)))
                .Tag(CoursesController.CacheTag)
                .AddPolicy<CoursesCachePolicy>());
        });

        return services;
    }
}
