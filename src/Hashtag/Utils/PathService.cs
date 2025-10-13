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

        return Path.IsPathRooted(path)
            ? Path.GetFullPath(path)
            : Path.GetFullPath(Path.Combine(_context.BaseDirectory, path));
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

        if (!Path.IsPathRooted(path))
        {
            return path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        }

        var relative = Path.GetRelativePath(_context.BaseDirectory, path);
        if (relative.StartsWith("..", StringComparison.Ordinal))
        {
            return path;
        }

        return relative.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }

    public string? NormalizeToRelative(string? path)
    {
        return path is null ? null : NormalizeToRelative(path);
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
