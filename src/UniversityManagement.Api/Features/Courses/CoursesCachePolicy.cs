using Microsoft.AspNetCore.OutputCaching;

namespace UniversityManagement.Api.Features.Courses;

/// <summary>
/// Не дозволяє записати у кеш відповідь, підготовлену до інвалідації кешу.
/// </summary>
public sealed class CoursesCachePolicy : IOutputCachePolicy
{
    private static readonly object GenerationItemKey = new();

    private readonly CoursesCacheGeneration _generation;

    public CoursesCachePolicy(CoursesCacheGeneration generation)
    {
        _generation = generation;
    }

    public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        // Фіксуємо покоління до того, як endpoint прочитає дані.
        context.HttpContext.Items[GenerationItemKey] = _generation.Current;
        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken)
        => ValueTask.CompletedTask;

    public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
    {
        // Якщо за час виконання запиту кеш інвалідували, відповідь уже застаріла.
        if (context.HttpContext.Items.TryGetValue(GenerationItemKey, out var captured)
            && captured is long generation
            && generation != _generation.Current)
        {
            context.AllowCacheStorage = false;
        }

        return ValueTask.CompletedTask;
    }
}
