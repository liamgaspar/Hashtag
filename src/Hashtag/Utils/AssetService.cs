using System;
using System.IO;

namespace Hashtag.Utils;

public class AssetService : IAssetService
{
    private readonly IPathService _pathService;

    public AssetService(IPathService pathService)
    {
        _pathService = pathService;
    }

    public string ImportAsset(string sourceFile)
    {
        if (!File.Exists(sourceFile))
        {
            throw new FileNotFoundException("File does not exist", sourceFile);
        }

        var relativeDestination = _pathService.CreateAssetPath(sourceFile);
        var absoluteDestination = _pathService.ToAbsolute(relativeDestination);
        File.Copy(sourceFile, absoluteDestination, overwrite: true);
        return relativeDestination;
    }

    public async Task<string> ImportAssetAsync(string sourceFile, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourceFile))
        {
            throw new FileNotFoundException("File does not exist", sourceFile);
        }

        var relativeDestination = _pathService.CreateAssetPath(sourceFile);
        var absoluteDestination = _pathService.ToAbsolute(relativeDestination);

        await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        await using var destStream = new FileStream(absoluteDestination, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
        await sourceStream.CopyToAsync(destStream, cancellationToken);

        return relativeDestination;
    }
}
