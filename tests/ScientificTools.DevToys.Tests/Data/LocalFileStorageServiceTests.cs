using DevToys.Api;
using ScientificTools.Data;

namespace ScientificTools.Tests.Data;

public sealed class LocalFileStorageServiceTests : IDisposable
{
    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"sc-test-{Guid.NewGuid():N}.bin");

    public void Dispose() => File.Delete(_filePath);

    [Fact]
    public async Task SaveAsync_WritesContentAndNormalizesExtension()
    {
        var storage = new FakeFileStorage(() => new FileStream(_filePath, FileMode.Create, FileAccess.Write));

        bool saved = await new LocalFileStorageService(storage).SaveAsync([1, 2, 3], "png");

        Assert.True(saved);
        Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(_filePath));
        Assert.Equal(new[] { ".png" }, storage.RequestedExtensions);
    }

    [Fact]
    public async Task SaveAsync_DialogCancelled_ReturnsFalse()
    {
        bool saved = await new LocalFileStorageService(new FakeFileStorage(() => null)).SaveAsync([1], ".svg");

        Assert.False(saved);
    }

    private sealed class FakeFileStorage(Func<FileStream?> openSaveStream) : IFileStorage
    {
        public string[] RequestedExtensions { get; private set; } = [];

        public string AppCacheDirectory => Path.GetTempPath();

        public ValueTask<FileStream?> PickSaveFileAsync(params string[] fileTypes)
        {
            RequestedExtensions = fileTypes;
            return ValueTask.FromResult(openSaveStream());
        }

        public ValueTask<SandboxedFileReader?> PickOpenFileAsync(params string[] fileTypes) => throw new NotSupportedException();

        public ValueTask<SandboxedFileReader[]> PickOpenFilesAsync(params string[] fileTypes) => throw new NotSupportedException();

        public ValueTask<string?> PickFolderAsync() => throw new NotSupportedException();

        public bool FileExists(string relativeOrAbsoluteFilePath) => false;

        public FileStream OpenReadFile(string relativeOrAbsoluteFilePath) => throw new NotSupportedException();

        public FileStream OpenWriteFile(string relativeOrAbsoluteFilePath, bool replaceIfExist) => throw new NotSupportedException();

        public FileInfo CreateSelfDestroyingTempFile(string? desiredFileExtension = null) => throw new NotSupportedException();
    }
}
