using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using UniversityManagement.Api.Data;
using UniversityManagement.Api.Tests.Features.Logging;

namespace UniversityManagement.Api.Tests;

/// <summary>
/// Фабрика тестового сервера для інтеграційних тестів.
/// Запускає API в середовищі "Testing" без Docker:
/// замість PostgreSQL використовується in-memory SQLite,
/// схема створюється через EnsureCreated.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    /// <summary>
    /// Збирає всі події Serilog цього тестового хоста (через ReadFrom.Services).
    /// </summary>
    public CollectingSink LogSink { get; } = new();

    public ApiFactory()
    {
        _connection.Open();

        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices((context, services) =>
        {
            if (context.Configuration["Testing:UseSqlite"] == "false")
            {
                // Some tests (e.g. health readiness) need the real provider to
                // exercise unavailable-database behavior.
                services.AddSingleton<ILogEventSink>(LogSink);
                return;
            }

            // Program.cs реєструє AppDbContext з Npgsql. EF Core додає сервіси
            // провайдера в application service provider, тому спочатку прибираємо
            // всі EF/Npgsql-реєстрації, а потім додаємо контекст знову на SQLite.
            var efDescriptors = services.Where(d =>
                    d.ServiceType.FullName?.StartsWith("Microsoft.EntityFrameworkCore") == true ||
                    d.ImplementationType?.FullName?.Contains("Npgsql") == true ||
                    d.ImplementationInstance?.GetType().FullName?.Contains("Npgsql") == true)
                .ToList();
            foreach (var descriptor in efDescriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            services.AddSingleton<ILogEventSink>(LogSink);
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
        }

        base.Dispose(disposing);
    }
}