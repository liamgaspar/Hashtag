using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hashtag.Data;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class PathService : IPathService
{
    private readonly LiteDbContext _context;
    private readonly string _vaultFullPath;
    private static bool _migrationExecuted;
    private static readonly object _migrationLock = new();

    public PathService(LiteDbContext context)
    {
        _context = context;
        _vaultFullPath = Path.GetFullPath(_context.VaultDirectory);

        EnsureVaultRelativeMigration();
    }

    public string CreateAssetPath(string sourceFile)
    {
        var extension = Path.GetExtension(sourceFile);
        var fileName = $"asset_{Guid.NewGuid():N}{extension}";
        var absolute = Path.Combine(_context.VaultDirectory, fileName);
        return ToRelative(absolute);
    }

    public string CreateThumbnailPath(Guid pageId)
    {
        var absolute = Path.Combine(_context.VaultDirectory, $"thumb_{pageId:N}.png");
        return ToRelative(absolute);
    }

    public string CreateSnapshotPath(Guid pageId, string name)
    {
        var absolute = Path.Combine(_context.VaultDirectory, $"snapshot_{pageId:N}_{Sanitize(name)}.json");
        return ToRelative(absolute);
    }

    public string ToAbsolute(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var relative = ToRelative(path);
        if (Path.IsPathRooted(relative))
        {
            return Path.GetFullPath(relative);
        }

        var combined = Path.Combine(_vaultFullPath, relative);
        return Path.GetFullPath(combined);
    }

    public string? ToAbsolute(string? path)
    {
        return path is null ? null : ToAbsolute(path);
    }

    public string ToRelative(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        path = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

        var vaultRoot = _vaultFullPath + Path.DirectorySeparatorChar;

        if (Path.IsPathRooted(path))
        {
            var absolute = Path.GetFullPath(path);
            if (!absolute.StartsWith(vaultRoot, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(absolute.TrimEnd(Path.DirectorySeparatorChar), _vaultFullPath, StringComparison.OrdinalIgnoreCase))
            {
                return absolute;
            }

            var relative = Path.GetRelativePath(_vaultFullPath, absolute);
            return NormalizeSeparators(relative);
        }

        // Handle legacy entries relative to the base directory (e.g. "vault/asset.png").
        var combinedFromBase = Path.GetFullPath(Path.Combine(_context.BaseDirectory, path));
        if (combinedFromBase.StartsWith(vaultRoot, StringComparison.OrdinalIgnoreCase))
        {
            var relative = Path.GetRelativePath(_vaultFullPath, combinedFromBase);
            return NormalizeSeparators(relative);
        }

        return NormalizeSeparators(path);
    }

    public string? ToRelative(string? path)
    {
        return path is null ? null : ToRelative(path);
    }

    public string ResolveToAbsolute(string path) => ToAbsolute(path);

    public string? ResolveToAbsolute(string? path) => ToAbsolute(path);

    public string NormalizeToRelative(string path) => ToRelative(path);

    public string? NormalizeToRelative(string? path) => ToRelative(path);

    private void EnsureVaultRelativeMigration()
    {
        if (_migrationExecuted)
        {
            return;
        }

        lock (_migrationLock)
        {
            if (_migrationExecuted)
            {
                return;
            }

            RunVaultRelativeMigration();
            _migrationExecuted = true;
        }
    }

    private void RunVaultRelativeMigration()
    {
        MigratePages();
        MigrateNotebooks();
        MigrateSnapshots();
    }

    private static string NormalizeSeparators(string value)
    {
        return value.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }

    private void MigratePages()
    {
        var collection = _context.GetCollection<Page>("pages");
        foreach (var page in collection.FindAll())
        {
            var updated = false;

            if (!string.IsNullOrWhiteSpace(page.ThumbnailPath))
            {
                var relative = ToRelative(page.ThumbnailPath);
                if (!string.Equals(relative, page.ThumbnailPath, StringComparison.Ordinal))
                {
                    page.ThumbnailPath = relative;
                    updated = true;
                }
            }

            if (!string.IsNullOrWhiteSpace(page.BackgroundAssetPath))
            {
                var relative = ToRelative(page.BackgroundAssetPath);
                if (!string.Equals(relative, page.BackgroundAssetPath, StringComparison.Ordinal))
                {
                    page.BackgroundAssetPath = relative;
                    updated = true;
                }
            }

            var objects = page.Document?.Objects ?? Enumerable.Empty<CanvasObject>();
            foreach (var image in objects.OfType<ImageCanvasObject>())
            {
                if (string.IsNullOrWhiteSpace(image.AssetPath))
                {
                    continue;
                }

                var relative = ToRelative(image.AssetPath);
                if (!string.Equals(relative, image.AssetPath, StringComparison.Ordinal))
                {
                    image.AssetPath = relative;
                    updated = true;
                }
            }

            if (updated)
            {
                collection.Update(page);
            }
        }
    }

    private void MigrateNotebooks()
    {
        var collection = _context.GetCollection<Notebook>("notebooks");
        foreach (var notebook in collection.FindAll())
        {
            if (string.IsNullOrWhiteSpace(notebook.CoverImagePath))
            {
                continue;
            }

            var relative = ToRelative(notebook.CoverImagePath);
            if (!string.Equals(relative, notebook.CoverImagePath, StringComparison.Ordinal))
            {
                notebook.CoverImagePath = relative;
                collection.Update(notebook);
            }
        }
    }

    private void MigrateSnapshots()
    {
        var collection = _context.GetCollection<Snapshot>("snapshots");
        foreach (var snapshot in collection.FindAll())
        {
            if (string.IsNullOrWhiteSpace(snapshot.AssetPath))
            {
                continue;
            }

            var relative = ToRelative(snapshot.AssetPath);
            if (!string.Equals(relative, snapshot.AssetPath, StringComparison.Ordinal))
            {
                snapshot.AssetPath = relative;
                collection.Update(snapshot);
            }
        }
    }

    private static string Sanitize(string input)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            input = input.Replace(invalid, '-');
        }

        return input;
    }
}
