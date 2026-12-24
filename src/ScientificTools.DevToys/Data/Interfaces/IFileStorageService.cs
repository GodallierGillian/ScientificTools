namespace ScientificTools.Data.Interfaces;

/// <summary>
/// Saves files chosen by the user. Abstracts DevToys' <see cref="DevToys.Api.IFileStorage"/> to ease unit testing.
/// </summary>
internal interface IFileStorageService
{
    /// <summary>
    /// Asks the user where to save a file, then writes the content.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <param name="fileExtension">The file extension, including the dot (e.g. <c>.png</c>).</param>
    /// <param name="cancellationToken">A token to cancel the write.</param>
    /// <returns>
    /// <see langword="true"/> when the file was written; <see langword="false"/> when the user cancelled the dialog.
    /// </returns>
    /// <exception cref="Utils.Exceptions.ExtensionException">The file could not be written.</exception>
    Task<bool> SaveAsync(byte[] content, string fileExtension, CancellationToken cancellationToken = default);
}
