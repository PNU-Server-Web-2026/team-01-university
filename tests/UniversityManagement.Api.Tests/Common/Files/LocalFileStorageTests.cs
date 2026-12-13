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

    [Fact]
    public async Task SaveAsync_Cancelled_RemovesEmptyFile()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _storage.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("data")), "txt", cts.Token));

        AssertNoFilesLeftBehind();
    }

    [Fact]
    public async Task SaveAsync_CancelledDuringCopy_RemovesPartialFile()
    {
        var content = new FaultingReadStream(Encoding.UTF8.GetBytes("partially written"), new OperationCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _storage.SaveAsync(content, "txt"));

        AssertNoFilesLeftBehind();
    }

    [Fact]
    public async Task SaveAsync_ContentReadFails_RemovesPartialFile()
    {
        var content = new FaultingReadStream(Encoding.UTF8.GetBytes("partially written"), new IOException("Simulated read failure."));

        var exception = await Assert.ThrowsAsync<IOException>(() => _storage.SaveAsync(content, "txt"));

        Assert.Equal("Simulated read failure.", exception.Message);
        AssertNoFilesLeftBehind();
    }

    [Fact]
    public async Task DeleteAsync_WhileStreamOpen_DeletesFileAndKeepsStreamReadable()
    {
        var key = await _storage.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes("photo")), "jpg");

        await using var stream = await _storage.OpenReadAsync(key);
        Assert.NotNull(stream);

        // На Windows без FileShare.Delete цей виклик падає з IOException.
        Assert.True(await _storage.DeleteAsync(key));
        Assert.False(File.Exists(Path.Combine(_rootPath, key)));

        // Уже відкритий потік лишається придатним для читання.
        using var reader = new StreamReader(stream!);
        Assert.Equal("photo", await reader.ReadToEndAsync());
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

    private void AssertNoFilesLeftBehind()
    {
        Assert.Empty(Directory.GetFiles(_rootPath));
    }

    /// <summary>
    /// Потік, який віддає частину даних, а потім падає заданим винятком —
    /// моделює скасування або помилку читання посеред запису файлу.
    /// </summary>
    private sealed class FaultingReadStream(byte[] payload, Exception failure) : Stream
    {
        private bool _payloadDelivered;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw failure;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_payloadDelivered)
            {
                return ValueTask.FromException<int>(failure);
            }

            _payloadDelivered = true;
            var count = Math.Min(payload.Length, buffer.Length);
            payload.AsMemory(0, count).CopyTo(buffer);
            return ValueTask.FromResult(count);
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
