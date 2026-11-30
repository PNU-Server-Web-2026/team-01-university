using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace UniversityManagement.Api.Tests.Features.OpenApi;

public class OpenApiEndpointsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public OpenApiEndpointsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task OpenApi_InDevelopment_ReturnsOkAndMetadata()
    {
        var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Development")).CreateClient();

        var scalarResponse = await client.GetAsync("/scalar/v1");
        var openApiResponse = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, scalarResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);

        var json = await openApiResponse.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);

        var info = document.RootElement.GetProperty("info");

        Assert.Equal("University Management API", info.GetProperty("title").GetString());
        Assert.Equal("v1", info.GetProperty("version").GetString());
        Assert.Equal("API для управління університетом", info.GetProperty("description").GetString());

        var ping = document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/ping")
            .GetProperty("get");

        Assert.True(ping.TryGetProperty("summary", out var summary));
Assert.Equal("GET /api/ping — повертає \"pong\" і поточний час UTC.", summary.GetString());
    }

    [Fact]
    public async Task OpenApi_OutsideDevelopment_ReturnsNotFound()
    {
        var client = _factory.WithWebHostBuilder(b => b.UseEnvironment("Production")).CreateClient();

        var scalarResponse = await client.GetAsync("/scalar/v1");
        var scalarRootResponse = await client.GetAsync("/scalar");
        var openApiResponse = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, scalarResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, scalarRootResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, openApiResponse.StatusCode);
    }
}
