using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UniversityManagement.Api.Features.Courses;

namespace UniversityManagement.Api.Tests.Features.Courses;

public class CoursesApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    private readonly ICourseService _courseService;
    private readonly IOutputCacheStore _outputCacheStore;

    public CoursesApiTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
        _courseService = factory.Services.GetRequiredService<ICourseService>();
        _outputCacheStore = factory.Services.GetRequiredService<IOutputCacheStore>();
        _courseService.Clear();
        _outputCacheStore.EvictByTagAsync(CoursesController.CacheTag, CancellationToken.None)
            .GetAwaiter().GetResult();
    }

    [Fact]
    public async Task GetAll_Empty_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/courses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var courses = await response.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(courses);
        Assert.Empty(courses);
    }

    [Fact]
    public async Task GetById_NotFound_Returns404()
    {
        var response = await _client.GetAsync("/api/courses/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidRequest_Returns201WithLocation()
    {
        var request = new CreateCourseRequest(
            "Introduction to Programming",
            "CS-101",
            3,
            50,
            1
        );

        var response = await _client.PostAsJsonAsync("/api/courses", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var location = response.Headers.Location;
        Assert.NotNull(location);

        var course = await response.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(course);
        Assert.EndsWith($"/api/courses/{course.Id}", location.ToString());
        Assert.Equal("Introduction to Programming", course.Title);
        Assert.Equal("CS-101", course.Code);
        Assert.Equal(3, course.Credits);
        Assert.Equal(50, course.Capacity);
        Assert.Equal(1, course.Semester);
    }

    [Fact]
    public async Task Create_InvalidCredits_Returns400()
    {
        var request = new CreateCourseRequest(
            "Introduction to Programming",
            "CS-101",
            20, // Invalid: must be 1-15
            50,
            1
        );

        var response = await _client.PostAsJsonAsync("/api/courses", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_Existing_Returns200()
    {
        // First create a course
        var createRequest = new CreateCourseRequest(
            "Data Structures",
            "CS-201",
            4,
            40,
            2
        );
        var createResponse = await _client.PostAsJsonAsync("/api/courses", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Then get it
        var response = await _client.GetAsync($"/api/courses/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var course = await response.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(course);
        Assert.Equal(created.Id, course.Id);
        Assert.Equal("Data Structures", course.Title);
    }

    [Fact]
    public async Task Update_Existing_Returns204()
    {
        // First create a course
        var createRequest = new CreateCourseRequest(
            "Database Systems",
            "CS-202",
            3,
            45,
            2
        );
        var createResponse = await _client.PostAsJsonAsync("/api/courses", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Then update it
        var updateRequest = new UpdateCourseRequest(
            "Advanced Database Systems",
            "CS-302",
            4,
            35,
            4
        );
        var response = await _client.PutAsJsonAsync($"/api/courses/{created.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await _client.GetAsync($"/api/courses/{created.Id}");
        var course = await getResponse.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(course);
        Assert.Equal(created.Id, course.Id);
        Assert.Equal("Advanced Database Systems", course.Title);
        Assert.Equal("CS-302", course.Code);
        Assert.Equal(4, course.Credits);
        Assert.Equal(35, course.Capacity);
        Assert.Equal(4, course.Semester);
    }

    [Fact]
    public async Task Update_NotFound_Returns404()
    {
        var updateRequest = new UpdateCourseRequest(
            "Machine Learning",
            "CS-401",
            5,
            25,
            5
        );

        var response = await _client.PutAsJsonAsync("/api/courses/999", updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Existing_Returns204()
    {
        // First create a course
        var createRequest = new CreateCourseRequest(
            "Artificial Intelligence",
            "CS-402",
            4,
            30,
            6
        );
        var createResponse = await _client.PostAsJsonAsync("/api/courses", createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<CourseResponse>();
        Assert.NotNull(created);

        // Then delete it
        var response = await _client.DeleteAsync($"/api/courses/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        var response = await _client.DeleteAsync("/api/courses/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AfterCreate_ReturnsList()
    {
        // Create two courses
        var request1 = new CreateCourseRequest("Introduction to Programming", "CS-101", 3, 50, 1);
        await _client.PostAsJsonAsync("/api/courses", request1);

        var request2 = new CreateCourseRequest("Data Structures", "CS-201", 4, 40, 2);
        await _client.PostAsJsonAsync("/api/courses", request2);

        // Get all
        var response = await _client.GetAsync("/api/courses");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var courses = await response.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(courses);
        Assert.Equal(2, courses.Count);
    }

    [Fact]
    public async Task GetAll_OutputCache_EvictsOnCreate_ReturnsFreshData()
    {
        // GET → відповідь кешується
        var first = await _client.GetAsync("/api/courses");
        var firstCourses = await first.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(firstCourses);
        Assert.Empty(firstCourses);

        // Зміна даних в обхід API не інвалідує кеш — GET віддає стару відповідь
        await _courseService.CreateAsync(
            new CreateCourseRequest("Bypassed Cache", "BC-1", 1, 10, 1));

        var cached = await _client.GetAsync("/api/courses");
        var cachedCourses = await cached.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(cachedCourses);
        Assert.Empty(cachedCourses);

        // POST через API → EvictByTagAsync інвалідує кеш
        var createResponse = await _client.PostAsJsonAsync(
            "/api/courses",
            new CreateCourseRequest("Fresh Course", "FC-1", 2, 20, 1));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var fresh = await _client.GetAsync("/api/courses");
        var freshCourses = await fresh.Content.ReadFromJsonAsync<List<CourseResponse>>();
        Assert.NotNull(freshCourses);
        Assert.Equal(2, freshCourses.Count);
        Assert.Contains(freshCourses, c => c.Title == "Fresh Course");
    }

    [Fact]
    public async Task GetAll_OutputCache_ConcurrentMutation_DoesNotStoreStaleResponse()
    {
        using var factory = new SlowCoursesApiFactory();
        using var client = factory.CreateClient();

        // GET починається до мутації і блокується після читання даних.
        var slowGetTask = client.GetAsync("/api/courses");
        await factory.Service.GetAllStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Мутація змінює дані та інвалідує кеш, поки GET ще не завершився.
        var createResponse = await client.PostAsJsonAsync(
            "/api/courses",
            new CreateCourseRequest("Created During Slow Get", "RACE-1", 3, 25, 1));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        factory.Service.AllowGetAllToContinue.TrySetResult();

        var slowGetResponse = await slowGetTask;
        slowGetResponse.EnsureSuccessStatusCode();

        // Наступний GET не має отримати стару відповідь, яку міг записати повільний GET.
        var finalResponse = await client.GetAsync("/api/courses");
        var finalCourses = await finalResponse.Content.ReadFromJsonAsync<List<CourseResponse>>();

        Assert.NotNull(finalCourses);
        Assert.Contains(finalCourses, c => c.Title == "Created During Slow Get");
    }

    private sealed class SlowCoursesApiFactory : WebApplicationFactory<Program>
    {
        public SlowCourseService Service { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICourseService>();
                services.AddSingleton<ICourseService>(Service);
            });
        }
    }

    private sealed class SlowCourseService : ICourseService
    {
        private readonly InMemoryCourseService _inner = new();

        public TaskCompletionSource GetAllStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource AllowGetAllToContinue { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<CourseResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => _inner.GetByIdAsync(id, cancellationToken);

        public async Task<IEnumerable<CourseResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var courses = await _inner.GetAllAsync(cancellationToken);

            // Блокуємо лише контрольований GET, щоб відтворити гонку.
            if (!GetAllStarted.Task.IsCompleted)
            {
                GetAllStarted.TrySetResult();
                await AllowGetAllToContinue.Task.WaitAsync(cancellationToken);
            }

            return courses;
        }

        public Task<CourseResponse> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default)
            => _inner.CreateAsync(request, cancellationToken);

        public Task<CourseResponse?> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken cancellationToken = default)
            => _inner.UpdateAsync(id, request, cancellationToken);

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
            => _inner.DeleteAsync(id, cancellationToken);

        public void Clear() => _inner.Clear();
    }
}
