using Microsoft.Extensions.DependencyInjection;

namespace UniversityManagement.Api.Common.Files;

/// <summary>
/// Extension методи для реєстрації сховища файлів.
/// </summary>
public static class FileStorageServiceCollectionExtensions
{
    /// <summary>
    /// Реєструє <see cref="IFileStorage"/> (локальна реалізація)
    /// з кореневою папкою з конфігурації (секція <c>FileStorage</c>).
    /// </summary>
    public static IServiceCollection AddFileStorage(this IServiceCollection services)
    {
        services.AddOptions<FileStorageOptions>()
            .BindConfiguration(FileStorageOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        return services;
    }
}
