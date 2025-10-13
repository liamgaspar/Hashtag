using System;
using System.IO;

namespace Hashtag.Utils;

public class AssetService
{
    private readonly PathService _pathService;

    public AssetService(PathService pathService)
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
        var absoluteDestination = _pathService.ResolveToAbsolute(relativeDestination);
        File.Copy(sourceFile, absoluteDestination, overwrite: true);
        return relativeDestination;
    }
}
