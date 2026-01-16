namespace Hashtag.Utils;

/// <summary>
/// Service for managing vault-relative paths and conversions.
/// </summary>
public interface IPathService
{
    /// <summary>
    /// Creates a vault-relative path for a new asset file.
    /// </summary>
    string CreateAssetPath(string sourceFile);

    /// <summary>
    /// Creates a vault-relative path for a page thumbnail.
    /// </summary>
    string CreateThumbnailPath(Guid pageId);

    /// <summary>
    /// Creates a vault-relative path for a snapshot file.
    /// </summary>
    string CreateSnapshotPath(Guid pageId, string name);

    /// <summary>
    /// Converts a vault-relative path to an absolute path.
    /// </summary>
    string ToAbsolute(string path);

    /// <summary>
    /// Converts a vault-relative or absolute path to a vault-relative path.
    /// </summary>
    string ToRelative(string path);

    /// <summary>
    /// Alias for ToAbsolute for backwards compatibility.
    /// </summary>
    string ResolveToAbsolute(string path);

    /// <summary>
    /// Alias for ToRelative for backwards compatibility.
    /// </summary>
    string NormalizeToRelative(string path);
}
