using Hashtag.Domain;

namespace Hashtag.Utils;

/// <summary>
/// Service for generating page thumbnails.
/// </summary>
public interface IThumbnailService
{
    /// <summary>
    /// Generates a thumbnail for the specified page.
    /// </summary>
    void Generate(Page page, string relativePath);

    /// <summary>
    /// Generates a thumbnail asynchronously.
    /// </summary>
    Task GenerateAsync(Page page, string relativePath, CancellationToken cancellationToken = default);
}
