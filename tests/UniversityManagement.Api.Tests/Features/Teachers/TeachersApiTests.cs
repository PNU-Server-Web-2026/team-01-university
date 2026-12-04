using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using UniversityManagement.Api.Features.Teachers;
using Xunit;

namespace UniversityManagement.Api.Tests.Features.Teachers;

public class TeachersApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public TeachersApiTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_ReturnsOkAndArray()
    {
        var response = await _client.GetAsync("/api/teachers");
        response.EnsureSuccessStatusCode();

        var teachers = await response.Content.ReadFromJsonAsync<TeacherResponse[]>();
        Assert.NotNull(teachers);
    }

    [Fact]
    public async Task GetById_NotExisting_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/teachers/9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation_AndCanBeFetched()
    {
        var request = new
        {
            firstName = "Ivan",
            lastName = "Franko",
            email = "ivan@test.com",
            academicTitle = "Professor"
        };

        var postResponse = await _client.PostAsJsonAsync("/api/teachers", request);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        Assert.NotNull(postResponse.Headers.Location);

        var json = await postResponse.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);

        Assert.Equal("Professor",
            document.RootElement.GetProperty("academicTitle").GetString());

        var createdTeacher = await postResponse.Content.ReadFromJsonAsync<TeacherResponse>();
        Assert.NotNull(createdTeacher);
        Assert.Equal("Ivan", createdTeacher.FirstName);
        Assert.Equal(AcademicTitle.Professor, createdTeacher.AcademicTitle);

        var getResponse = await _client.GetAsync(postResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetchedTeacher = await getResponse.Content.ReadFromJsonAsync<TeacherResponse>();
        Assert.Equal(createdTeacher, fetchedTeacher);
    }

    [Fact]
    public async Task Update_Existing_ReturnsNoContent()
    {
        var createRequest = new CreateTeacherRequest(
            "Taras", "Shevchenko", "taras@test.com",
            AcademicTitle.AssociateProfessor);

        var postResponse = await _client.PostAsJsonAsync("/api/teachers", createRequest);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var createdTeacher = await postResponse.Content.ReadFromJsonAsync<TeacherResponse>();
        Assert.NotNull(createdTeacher);

        var updateRequest = new UpdateTeacherRequest(
            "Taras", "Shevchenko", "newemail@test.com",
            AcademicTitle.Professor);

        var putResponse = await _client.PutAsJsonAsync(
            $"/api/teachers/{createdTeacher.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.NoContent, putResponse.StatusCode);

        var getResponse = await _client.GetAsync(
            $"/api/teachers/{createdTeacher.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var updatedTeacher = await getResponse.Content.ReadFromJsonAsync<TeacherResponse>();

        Assert.NotNull(updatedTeacher);
        Assert.Equal("newemail@test.com", updatedTeacher.Email);
        Assert.Equal(AcademicTitle.Professor, updatedTeacher.AcademicTitle);
    }

    [Fact]
    public async Task Update_NotExisting_ReturnsNotFound()
    {
        var updateRequest = new UpdateTeacherRequest(
            "Test", "Test", "test@test.com", AcademicTitle.Assistant);

        var putResponse = await _client.PutAsJsonAsync(
            "/api/teachers/9999", updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, putResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_Existing_ReturnsNoContent()
    {
        var createRequest = new CreateTeacherRequest(
            "Lesya", "Ukrainka", "lesya@test.com",
            AcademicTitle.SeniorLecturer);

        var postResponse = await _client.PostAsJsonAsync("/api/teachers", createRequest);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var createdTeacher = await postResponse.Content.ReadFromJsonAsync<TeacherResponse>();
        Assert.NotNull(createdTeacher);

        var deleteResponse = await _client.DeleteAsync(
            $"/api/teachers/{createdTeacher.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync(
            $"/api/teachers/{createdTeacher.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_NotExisting_ReturnsNotFound()
    {
        var deleteResponse = await _client.DeleteAsync("/api/teachers/9999");
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
    }
}
