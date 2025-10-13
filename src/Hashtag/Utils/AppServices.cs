using System;
using Hashtag.Data;

namespace Hashtag.Utils;

public static class AppServices
{
    private static LiteDbContext? _context;
    private static INotebookRepository? _notebooks;
    private static IPageRepository? _pages;
    private static PathService? _paths;
    private static ThumbnailService? _thumbnails;
    private static AssetService? _assets;
    private static SnapshotService? _snapshots;
    private static ZipService? _zip;

    public static LiteDbContext Context
    {
        get
        {
            if (_context is null)
            {
                _context = new LiteDbContext();
                AppDomain.CurrentDomain.ProcessExit += (_, _) => _context.Dispose();
            }

            return _context;
        }
    }

    public static INotebookRepository Notebooks => _notebooks ??= new NotebookRepository(Context, Paths);

    public static IPageRepository Pages => _pages ??= new PageRepository(Context, Paths);

    public static PathService Paths => _paths ??= new PathService(Context);

    public static ThumbnailService Thumbnails => _thumbnails ??= new ThumbnailService(Paths);

    public static AssetService Assets => _assets ??= new AssetService(Paths);

    public static SnapshotService Snapshots => _snapshots ??= new SnapshotService(Paths);

    public static ZipService Zip => _zip ??= new ZipService(Notebooks, Pages, Paths);
}
