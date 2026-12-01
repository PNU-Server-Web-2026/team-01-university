using System.Text;
using UniversityManagement.Api.Common.Files;

namespace UniversityManagement.Api.Tests.Common.Files;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _rootPath;
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        _rootPath = Path.Combine(Path.GetTempPath(), "filestorage-tests", Guid.NewGuid().ToString("N"));
        _storage = new LocalFileStorage(_rootPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_GeneratesGuidKey_AndRoundtripsContent()
    {
        var content = new MemoryStream(Encoding.UTF8.GetBytes("hello world"));

        var key = await _storage.SaveAsync(content, ".txt");

        Assert.Matches(@"^[0-9a-f]{32}\.txt$", key);
        Assert.Equal(key, Path.GetFileName(key));

        await using var read = await _storage.OpenReadAsync(key);
        Assert.NotNull(read);
        using var reader = new StreamReader(read);
        Assert.Equal("hello world", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task SaveAsync_DoesNotUseOriginalFileName()
    {
        var content = new MemoryStream(Encoding.UTF8.GetBytes("data"));

        var key = await _storage.SaveAsync(content, "pdf");

        Assert.DoesNotContain('/', key);
        Assert.DoesNotContain('\\', key);
        Assert.False(key.Contains("..", StringComparison.Ordinal));
        Assert.EndsWith(".pdf", key);
    }

    [Fact]
    public async Task SaveAsync_SanitizesMaliciousExtension()
    {
        var content = new MemoryStream(Encoding.UTF8.GetBytes("data"));

        var key = await _storage.SaveAsync(content, "../../etc/passwd");

        Assert.EndsWith(".etcpasswd", key);
        Assert.Equal(key, Path.GetFileName(key));
        Assert.True(File.Exists(Path.Combine(_rootPath, key)));
    }

    [Fact]
    public async Task OpenReadAsync_MissingKey_ReturnsNull()
    {
        Assert.Null(await _storage.OpenReadAsync(Guid.NewGuid().ToString("N") + ".bin"));
    }

    [Fact]
    public async Task DeleteAsync_ExistingKey_DeletesFile()
    {
        var key = await _storage.SaveAsync(new MemoryStream(new byte[] { 1, 2, 3 }), "bin");

        Assert.True(await _storage.DeleteAsync(key));
        Assert.False(File.Exists(Path.Combine(_rootPath, key)));
        Assert.False(await _storage.DeleteAsync(key));
    }

    [Fact]
    public async Task SaveAsync_EachCallGeneratesUniqueKey()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 5; i++)
        {
            var key = await _storage.SaveAsync(new MemoryStream(new byte[] { (byte)i }), "bin");
            Assert.True(keys.Add(key), $"Duplicate key generated: {key}");
        }
    }

    [Fact]
    public async Task SaveAsync_NullStream_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _storage.SaveAsync(null!, "txt"));
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("..\\..\\windows\\system32\\drivers\\etc\\hosts")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("subdir/file.txt")]
    [InlineData("..")]
    [InlineData("")]
    public async Task OpenReadAsync_PathTraversalKey_Throws(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(key));
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("..\\..\\windows\\system32\\drivers\\etc\\hosts")]
    [InlineData("/etc/passwd")]
    [InlineData("subdir/file.txt")]
    public async Task DeleteAsync_PathTraversalKey_Throws(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _storage.DeleteAsync(key));
    }

    [Fact]
    public async Task PathTraversal_CannotEscapeRootDirectory()
    {
        // Файл за межами кореневої папки не повинен бути прочитаний або видалений.
        var outsidePath = Path.Combine(Path.GetTempPath(), $"outside-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(outsidePath, "secret");
        try
        {
            var relativeKey = Path.GetRelativePath(_rootPath, outsidePath);

            await Assert.ThrowsAsync<ArgumentException>(() => _storage.OpenReadAsync(relativeKey));
            await Assert.ThrowsAsync<ArgumentException>(() => _storage.DeleteAsync(relativeKey));

            Assert.True(File.Exists(outsidePath));
        }
        finally
        {
            File.Delete(outsidePath);
        }
    }
}
