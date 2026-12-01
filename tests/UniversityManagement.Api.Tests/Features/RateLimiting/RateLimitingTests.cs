using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UniversityManagement.Api.Common;

namespace UniversityManagement.Api.Tests.Features.RateLimiting;

public class RateLimitingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task NPlusOneRequest_Returns429WithRetryAfterAndProblemDetails()
    {
        var permitLimit = factory.Services.GetRequiredService<IOptions<RateLimitingOptions>>()
            .Value.PermitLimit;

        for (var i = 0; i < permitLimit; i++)
        {
            var allowed = await _client.GetAsync("/api/ping");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        var rejected = await _client.GetAsync("/api/ping");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);

        var retryAfter = rejected.Headers.RetryAfter;
        Assert.NotNull(retryAfter);
        Assert.True(retryAfter.Delta > TimeSpan.Zero);

        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);

        var problem = await rejected.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status429TooManyRequests, problem.Status);
    }

    [Fact]
    public async Task HealthCheck_IsNotRateLimited()
    {
        var permitLimit = factory.Services.GetRequiredService<IOptions<RateLimitingOptions>>()
            .Value.PermitLimit;

        for (var i = 0; i <= permitLimit; i++)
        {
            var response = await _client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
