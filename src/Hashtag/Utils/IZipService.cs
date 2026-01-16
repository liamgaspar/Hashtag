namespace Hashtag.Utils;

/// <summary>
/// Service for exporting and importing notebooks as ZIP archives.
/// </summary>
public interface IZipService
{
    /// <summary>
    /// Exports a notebook and all its assets to a ZIP file.
    /// </summary>
    void ExportNotebook(Guid notebookId, string destination);

    /// <summary>
    /// Imports a notebook from a ZIP file and returns the new notebook ID.
    /// </summary>
    Guid ImportNotebook(string source);

    /// <summary>
    /// Exports a notebook asynchronously.
    /// </summary>
    Task ExportNotebookAsync(Guid notebookId, string destination, CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports a notebook asynchronously.
    /// </summary>
    Task<Guid> ImportNotebookAsync(string source, CancellationToken cancellationToken = default);
}
