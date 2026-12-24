using DevToys.Api;
using ScientificTools.Data.Interfaces;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Data;

/// <summary>
/// Saves files on the local file system through the save dialog provided by DevToys.
/// </summary>
internal sealed class LocalFileStorageService : IFileStorageService
{
    private readonly IFileStorage _fileStorage;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalFileStorageService"/> class.
    /// </summary>
    /// <param name="fileStorage">The DevToys file storage service.</param>
    public LocalFileStorageService(IFileStorage fileStorage)
    {
        ArgumentNullException.ThrowIfNull(fileStorage);
        _fileStorage = fileStorage;
    }

    /// <inheritdoc/>
    public async Task<bool> SaveAsync(byte[] content, string fileExtension, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileExtension);

        string normalizedExtension = fileExtension.StartsWith('.') ? fileExtension : "." + fileExtension;

        Stream? stream;
        try
        {
            stream = await _fileStorage.PickSaveFileAsync(normalizedExtension);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ExtensionException($"Unable to open the save dialog for '{normalizedExtension}'.", ex);
        }

        if (stream is null)
        {
            return false; // Cancelled by the user.
        }

        try
        {
            await using (stream)
            {
                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ExtensionException("Unable to write the exported file.", ex);
        }

        return true;
    }
}
