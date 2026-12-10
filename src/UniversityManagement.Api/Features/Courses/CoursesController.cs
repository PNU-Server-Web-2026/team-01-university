using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace UniversityManagement.Api.Features.Courses;

/// <summary>
/// Контролер для керування навчальними курсами.
/// </summary>
[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    /// <summary>Назва output-cache політики для списку курсів.</summary>
    public const string CachePolicyName = "courses";

    /// <summary>Тег кешу, за яким інвалідуються відповіді списку курсів.</summary>
    public const string CacheTag = "courses";

    private readonly ICourseService _courseService;
    private readonly IOutputCacheStore _outputCacheStore;
    private readonly CoursesCacheGeneration _cacheGeneration;

    public CoursesController(
        ICourseService courseService,
        IOutputCacheStore outputCacheStore,
        CoursesCacheGeneration cacheGeneration)
    {
        _courseService = courseService;
        _outputCacheStore = outputCacheStore;
        _cacheGeneration = cacheGeneration;
    }

    /// <summary>
    /// GET /api/courses — отримати всі курси.
    /// Відповідь кешується (політика <see cref="CachePolicyName"/>).
    /// Інвалідація виконується за тегом <see cref="CacheTag"/> після змін.
    /// </summary>
    [HttpGet]
    [OutputCache(PolicyName = CachePolicyName)]
    [ProducesResponseType(typeof(IEnumerable<CourseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CourseResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var courses = await _courseService.GetAllAsync(cancellationToken);
        return Ok(courses);
    }

    /// <summary>
    /// GET /api/courses/{id} — отримати курс за ідентифікатором.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CourseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var course = await _courseService.GetByIdAsync(id, cancellationToken);
        if (course == null)
        {
            return NotFound();
        }

        return Ok(course);
    }

    /// <summary>
    /// POST /api/courses — створити новий курс.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CourseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CourseResponse>> Create(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var course = await _courseService.CreateAsync(request, cancellationToken);
        await InvalidateCoursesCacheAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
    }

    /// <summary>
    /// PUT /api/courses/{id} — оновити курс.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCourseRequest request,
        CancellationToken cancellationToken)
    {
        var course = await _courseService.UpdateAsync(id, request, cancellationToken);
        if (course == null)
        {
            return NotFound();
        }

        await InvalidateCoursesCacheAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// DELETE /api/courses/{id} — видалити курс.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _courseService.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return NotFound();
        }

        await InvalidateCoursesCacheAsync(cancellationToken);
        return NoContent();
    }

    private async Task InvalidateCoursesCacheAsync(CancellationToken cancellationToken)
    {
        // Спочатку підвищуємо покоління, щоб in-flight GET не зберіг стару відповідь.
        _cacheGeneration.Advance();
        await _outputCacheStore.EvictByTagAsync(CacheTag, cancellationToken);
    }
}
