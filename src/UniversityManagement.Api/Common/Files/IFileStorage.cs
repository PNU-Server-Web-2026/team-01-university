namespace UniversityManagement.Api.Common.Files;

/// <summary>
/// Абстракція сховища файлів. Робота з файлами ізольована за цим інтерфейсом:
/// сьогодні реалізація — локальна папка, завтра можна підмінити на хмарне сховище.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Зберігає вміст файлу та повертає згенерований ключ (ім'я) файлу.
    /// Оригінальна назва файлу не використовується як ключ.
    /// </summary>
    /// <remarks>
    /// Якщо запис перервано (скасування або помилка читання <paramref name="content"/>),
    /// створений файл видаляється, а виняток прокидається далі — ключ не повертається.
    /// </remarks>
    /// <param name="content">Вміст файлу.</param>
    /// <param name="extension">Розширення файлу (з крапкою або без, наприклад ".pdf" або "pdf").</param>
    /// <param name="cancellationToken">Токен скасування.</param>
    /// <returns>Ключ згенерованого файлу для подальшого читання/видалення.</returns>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken = default);

    /// <summary>
    /// Відкриває файл для читання за ключем.
    /// </summary>
    /// <returns>Потік із вмістом файлу або <see langword="null"/>, якщо файл не знайдено.</returns>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Видаляє файл за ключем.
    /// </summary>
    /// <returns><see langword="true"/>, якщо файл було видалено; <see langword="false"/>, якщо його не існувало.</returns>
    Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);
}
