using Hashtag.Domain;

namespace Hashtag.Utils;

/// <summary>
/// Service for managing canvas snapshots (versioning).
/// </summary>
public interface ISnapshotService
{
    /// <summary>
    /// Creates a new snapshot of a page's canvas document.
    /// </summary>
    Snapshot CreateSnapshot(Page page, string name);

    /// <summary>
    /// Restores a canvas document from a snapshot.
    /// </summary>
    CanvasDocument RestoreSnapshot(Snapshot snapshot);

    /// <summary>
    /// Creates a snapshot asynchronously.
    /// </summary>
    Task<Snapshot> CreateSnapshotAsync(Page page, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Restores a snapshot asynchronously.
    /// </summary>
    Task<CanvasDocument> RestoreSnapshotAsync(Snapshot snapshot, CancellationToken cancellationToken = default);
}
