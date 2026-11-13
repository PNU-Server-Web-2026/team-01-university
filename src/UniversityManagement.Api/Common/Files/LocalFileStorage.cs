using System.Text;
using Microsoft.Extensions.Options;

namespace UniversityManagement.Api.Common.Files;

/// <summary>
/// Реалізація <see cref="IFileStorage"/> на локальній файловій системі.
/// Файли зберігаються в кореневій папці з конфігурації під іменами
/// <c>{Guid}.{розширення}</c> — оригінальна назва файлу не використовується.
/// Усі ключі валідуються, щоб унеможливити path traversal поза кореневою папкою.
/// </summary>
public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;
    private readonly string _rootPrefix;
    private static readonly StringComparison _pathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public LocalFileStorage(IOptions<FileStorageOptions> options)
        : this(options.Value.RootPath)
    {
    }

    public LocalFileStorage(string rootPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        _rootPath = Path.GetFullPath(rootPath);
        _rootPrefix = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var ext = SanitizeExtension(extension);
        var key = ext.Length == 0
            ? Guid.NewGuid().ToString("N")
            : $"{Guid.NewGuid():N}.{ext}";

        // Ключ згенерований тут — безпечний; ResolvePath все одно застосовується для єдинообразності.
        var path = ResolveFullPath(key);

        await using (var fileStream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        return key;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = ResolveFullPath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = ResolveFullPath(key);
        if (!File.Exists(path))
        {
            return Task.FromResult(false);
        }

        File.Delete(path);
        return Task.FromResult(true);
    }

    /// <summary>
    /// Перетворює ключ на абсолютний шлях і переконується, що він лежить
    /// строго всередині кореневої папки. Ключі з роздільниками шляхів,
    /// кореневими шляхами або виходом за межі кореня відхиляються.
    /// </summary>
    private string ResolveFullPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key)
            || key.Contains("..", StringComparison.Ordinal)
            || key.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || Path.IsPathRooted(key)
            || key.Contains('/')
            || key.Contains('\\'))
        {
            throw new ArgumentException("Invalid file storage key.", nameof(key));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, key));
        if (!fullPath.StartsWith(_rootPrefix, _pathComparison))
        {
            throw new ArgumentException("File storage key escapes the root directory.", nameof(key));
        }

        return fullPath;
    }

    /// <summary>
    /// Залишає в розширенні лише літери та цифри, прибираючи крапки,
    /// роздільники шляхів та інші небезпечні символи.
    /// </summary>
    private static string SanitizeExtension(string extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        var trimmed = extension.Trim().TrimStart('.');
        var builder = new StringBuilder(trimmed.Length);
        foreach (var c in trimmed)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
        }

        var sanitized = builder.ToString();
        if (sanitized.Length == 0)
        {
            throw new ArgumentException("File extension contains no valid characters.", nameof(extension));
        }

        return sanitized;
    }
}
