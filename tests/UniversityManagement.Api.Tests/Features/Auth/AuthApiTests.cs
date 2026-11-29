using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniversityManagement.Api.Data;
using UniversityManagement.Api.Features.Auth;

namespace UniversityManagement.Api.Tests.Features.Auth;

public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object RegisterPayload(string email, string password) =>
        new { email, password };

    [Fact]
    public async Task Register_ValidRequest_Returns201()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegisterPayload("student@example.com", "Password123"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_WeakPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegisterPayload("weak@example.com", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_PasswordWithoutLowercase_Returns201_WhenOnlyUppercaseAndDigitRequired()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegisterPayload("upperonly@example.com", "PASSWORD123"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var payload = RegisterPayload("dup@example.com", "Password123");

        var first = await _client.PostAsJsonAsync("/api/auth/register", payload);
        var second = await _client.PostAsJsonAsync("/api/auth/register", payload);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_ConcurrentSameEmail_ReturnsSingle201AndConflict()
    {
        var email = $"race-{Guid.NewGuid():N}@example.com";
        var payload = RegisterPayload(email, "Password123");

        var requests = Enumerable.Range(0, 2)
            .Select(_ => _client.PostAsJsonAsync("/api/auth/register", payload));

        var responses = await Task.WhenAll(requests);
        var statusCodes = responses.Select(r => r.StatusCode).OrderBy(c => (int)c).ToArray();

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statusCodes);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var usersCount = await db.Users.CountAsync(u => u.Email == email);
        Assert.Equal(1, usersCount);
    }

    [Fact]
    public async Task Register_EmailLongerThan256_Returns400()
    {
        var longLocalPart = new string('a', 260);
        var email = $"{longLocalPart}@example.com";

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegisterPayload(email, "Password123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_StoresPasswordAsHash_NotPlainText()
    {
        const string email = "hash@example.com";
        const string password = "Password123";

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegisterPayload(email, password));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == email);

        Assert.NotNull(user.PasswordHash);
        Assert.NotEqual(password, user.PasswordHash);
    }
}
