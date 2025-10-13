using System;
using System.IO;
using Hashtag.Data;

namespace Hashtag.Utils;

public class PathService
{
    private readonly LiteDbContext _context;

    public PathService(LiteDbContext context)
    {
        _context = context;
    }

    public string CreateAssetPath(string sourceFile)
    {
        var extension = Path.GetExtension(sourceFile);
        var fileName = $"asset_{Guid.NewGuid():N}{extension}";
        var absolute = Path.Combine(_context.VaultDirectory, fileName);
        return NormalizeToRelative(absolute);
    }

    public string CreateThumbnailPath(Guid pageId)
    {
        var absolute = Path.Combine(_context.VaultDirectory, $"thumb_{pageId:N}.png");
        return NormalizeToRelative(absolute);
    }

    public string CreateSnapshotPath(Guid pageId, string name)
    {
        var absolute = Path.Combine(_context.VaultDirectory, $"snapshot_{pageId:N}_{Sanitize(name)}.json");
        return NormalizeToRelative(absolute);
    }

    public string ResolveToAbsolute(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        var relative = NormalizeToRelative(path);
        var combined = Path.Combine(_context.VaultDirectory, relative);
        return Path.GetFullPath(combined);
    }

    public string? ResolveToAbsolute(string? path)
    {
        return path is null ? null : ResolveToAbsolute(path);
    }

    public string NormalizeToRelative(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        path = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);

        var vaultFull = Path.GetFullPath(_context.VaultDirectory);
        var vaultRoot = vaultFull + Path.DirectorySeparatorChar;

        if (Path.IsPathRooted(path))
        {
            var absolute = Path.GetFullPath(path);
            if (!absolute.StartsWith(vaultRoot, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(absolute.TrimEnd(Path.DirectorySeparatorChar), vaultFull, StringComparison.OrdinalIgnoreCase))
            {
                return absolute;
            }

            var relative = Path.GetRelativePath(vaultFull, absolute);
            return NormalizeSeparators(relative);
        }

        // Handle legacy entries relative to the base directory (e.g. "vault/asset.png").
        var combinedFromBase = Path.GetFullPath(Path.Combine(_context.BaseDirectory, path));
        if (combinedFromBase.StartsWith(vaultRoot, StringComparison.OrdinalIgnoreCase))
        {
            var relative = Path.GetRelativePath(vaultFull, combinedFromBase);
            return NormalizeSeparators(relative);
        }

        return NormalizeSeparators(path);
    }

    public string? NormalizeToRelative(string? path)
    {
        return path is null ? null : NormalizeToRelative(path);
    }

    private static string NormalizeSeparators(string value)
    {
        return value.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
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
