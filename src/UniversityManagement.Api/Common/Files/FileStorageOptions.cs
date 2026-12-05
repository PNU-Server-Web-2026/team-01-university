using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.Api.Common.Files;

/// <summary>
/// Налаштування локального сховища файлів.
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>
    /// Коренева папка, у якій зберігаються файли. Відносний шлях
    /// обчислюється від поточної робочої директорії застосунку.
    /// </summary>
    [Required(ErrorMessage = "RootPath is required.")]
    public string RootPath { get; init; } = "uploads";
}
