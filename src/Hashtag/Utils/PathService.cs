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
        return Path.Combine(_context.VaultDirectory, fileName);
    }

    public string CreateThumbnailPath(Guid pageId)
    {
        return Path.Combine(_context.VaultDirectory, $"thumb_{pageId:N}.png");
    }

    public string CreateSnapshotPath(Guid pageId, string name)
    {
        return Path.Combine(_context.VaultDirectory, $"snapshot_{pageId:N}_{Sanitize(name)}.json");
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
