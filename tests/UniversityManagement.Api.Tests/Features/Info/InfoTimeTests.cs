using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using UniversityManagement.Api.Features.Info;

namespace UniversityManagement.Api.Tests.Features.Info;

/// <summary>
/// Приклад тесту з FakeTimeProvider: час керується вручну, без очікування.
/// </summary>
public class InfoTimeTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task GetInfo_ReturnsTimeFromTimeProvider_AndFollowsAdvancedTime()
    {
        // 1. Встановлюємо час
        var startTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var fakeTime = new FakeTimeProvider(startTime);

        using var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(fakeTime);
            }))
            .CreateClient();

        // 2. Викликаємо метод
        var before = await client.GetFromJsonAsync<InfoResponse>("/api/info");

        // 3. Перемотуємо час на 48 годин
        fakeTime.Advance(TimeSpan.FromHours(48));

        // 4. Викликаємо ще раз
        var after = await client.GetFromJsonAsync<InfoResponse>("/api/info");

        // 5. Перевіряємо результат
        Assert.NotNull(before);
        Assert.NotNull(after);
        Assert.Equal(startTime, before.ServerTimeUtc);
        Assert.Equal(startTime.AddHours(48), after.ServerTimeUtc);
    }
}
