using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class SnapshotService
{
    private readonly PathService _pathService;

    public SnapshotService(PathService pathService)
    {
        _pathService = pathService;
    }

    public Snapshot CreateSnapshot(Page page, string name)
    {
        ArgumentNullException.ThrowIfNull(page);

        var snapshot = new Snapshot
        {
            PageId = page.Id,
            Name = name
        };

        var path = _pathService.CreateSnapshotPath(page.Id, name);
        var normalized = _pathService.NormalizeToRelative(path);
        snapshot.AssetPath = normalized;

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
        };
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());

        var json = JsonSerializer.Serialize(page.Document, options);

        var destination = _pathService.ResolveToAbsolute(normalized);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.WriteAllText(destination, json);
        return snapshot;
    }

    public CanvasDocument RestoreSnapshot(Snapshot snapshot)
    {
        if (snapshot.AssetPath is null)
        {
            throw new InvalidOperationException("Snapshot does not contain serialized data.");
        }

        var normalized = _pathService.NormalizeToRelative(snapshot.AssetPath);
        if (!string.Equals(normalized, snapshot.AssetPath, StringComparison.Ordinal))
        {
            snapshot.AssetPath = normalized;
        }

        var source = _pathService.ResolveToAbsolute(snapshot.AssetPath);
        var json = File.ReadAllText(source);
        var options = new JsonSerializerOptions();
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());
        return JsonSerializer.Deserialize<CanvasDocument>(json, options) ?? new CanvasDocument();
    }
}
