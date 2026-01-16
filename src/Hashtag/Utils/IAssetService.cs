namespace Hashtag.Utils;

/// <summary>
/// Service for importing assets into the vault.
/// </summary>
public interface IAssetService
{
    /// <summary>
    /// Imports an external file into the vault and returns its relative path.
    /// </summary>
    string ImportAsset(string sourceFile);

    /// <summary>
    /// Imports an external file asynchronously.
    /// </summary>
    Task<string> ImportAssetAsync(string sourceFile, CancellationToken cancellationToken = default);
}
