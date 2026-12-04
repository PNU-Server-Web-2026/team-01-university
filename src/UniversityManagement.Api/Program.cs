using UniversityManagement.Api.Data;
using UniversityManagement.Api.Features.Health;
using UniversityManagement.Api.Common;
using UniversityManagement.Api.Features.Courses;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((serviceProvider, loggerConfiguration) =>
    loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(serviceProvider)
        .Enrich.FromLogContext());

// Сервіси. Реєстрацію сервісів конкретних фіч додавайте через extension-методи
// у папці фічі (наприклад, builder.Services.AddHotelsFeature();), див. CONTRIBUTING.md.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
// Абстракція часу: час беремо через TimeProvider, а не напряму із системного годинника,
// щоб у тестах його можна було підмінити (FakeTimeProvider).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi();
builder.Services.AddOptions<UniversityOptions>()
    .BindConfiguration(UniversityOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddHealthFeature();
builder.Services.AddCoursesFeature();

var app = builder.Build();

// HTTP-конвеєр.
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    // OpenAPI-документ: /openapi/v1.json
    app.MapOpenApi();
}

app.MapControllers();
app.MapHealthFeature();

app.Run();

// Потрібно для інтеграційних тестів (WebApplicationFactory<Program>).
public partial class Program;
