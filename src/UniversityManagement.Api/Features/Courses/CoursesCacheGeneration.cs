namespace UniversityManagement.Api.Features.Courses;

/// <summary>
/// Лічильник поколінь кешу курсів. Збільшується перед інвалідацією кешу,
/// щоб відповідь GET, який почався до зміни, не потрапила в актуальний кеш.
/// </summary>
public sealed class CoursesCacheGeneration
{
    private long _current;

    /// <summary>Поточне покоління кешу.</summary>
    public long Current => Interlocked.Read(ref _current);

    /// <summary>Переходить до наступного покоління й повертає його номер.</summary>
    public long Advance() => Interlocked.Increment(ref _current);
}
