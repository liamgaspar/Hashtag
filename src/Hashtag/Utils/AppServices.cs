using System;
using Hashtag.AppConfig;
using Hashtag.Data;

namespace Hashtag.Utils;

/// <summary>
/// Provides access to application services via the DI container.
/// This class serves as a bridge for Windows Forms components that cannot use constructor injection.
/// </summary>
public static class AppServices
{
    /// <summary>
    /// Gets the LiteDB context from the DI container.
    /// </summary>
    public static LiteDbContext Context => ServiceLocator.GetRequiredService<LiteDbContext>();

    /// <summary>
    /// Gets the notebook repository from the DI container.
    /// </summary>
    public static INotebookRepository Notebooks => ServiceLocator.GetRequiredService<INotebookRepository>();

    /// <summary>
    /// Gets the page repository from the DI container.
    /// </summary>
    public static IPageRepository Pages => ServiceLocator.GetRequiredService<IPageRepository>();

    /// <summary>
    /// Gets the path service from the DI container.
    /// </summary>
    public static IPathService Paths => ServiceLocator.GetRequiredService<IPathService>();

    /// <summary>
    /// Gets the thumbnail service from the DI container.
    /// </summary>
    public static IThumbnailService Thumbnails => ServiceLocator.GetRequiredService<IThumbnailService>();

    /// <summary>
    /// Gets the asset service from the DI container.
    /// </summary>
    public static IAssetService Assets => ServiceLocator.GetRequiredService<IAssetService>();

    /// <summary>
    /// Gets the snapshot service from the DI container.
    /// </summary>
    public static ISnapshotService Snapshots => ServiceLocator.GetRequiredService<ISnapshotService>();

    /// <summary>
    /// Gets the ZIP service from the DI container.
    /// </summary>
    public static IZipService Zip => ServiceLocator.GetRequiredService<IZipService>();
}
