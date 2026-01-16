using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class SnapshotService : ISnapshotService
{
    private readonly IPathService _pathService;

    public SnapshotService(IPathService pathService)
    {
        _pathService = pathService;
    }

    public async Task<Snapshot> CreateSnapshotAsync(Page page, string name, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(page);

        var snapshot = new Snapshot
        {
            PageId = page.Id,
            Name = name
        };

        var path = _pathService.CreateSnapshotPath(page.Id, name);
        var relativePath = _pathService.ToRelative(path);
        snapshot.AssetPath = relativePath;

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
        };
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());

        var json = JsonSerializer.Serialize(page.Document, options);

        var destination = _pathService.ToAbsolute(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        await File.WriteAllTextAsync(destination, json, cancellationToken);
        return snapshot;
    }

    public async Task<CanvasDocument> RestoreSnapshotAsync(Snapshot snapshot, CancellationToken cancellationToken = default)
    {
        if (snapshot.AssetPath is null)
        {
            throw new InvalidOperationException("Snapshot does not contain serialized data.");
        }

        var relativePath = _pathService.ToRelative(snapshot.AssetPath);
        snapshot.AssetPath = relativePath;

        var source = _pathService.ToAbsolute(relativePath);
        var json = await File.ReadAllTextAsync(source, cancellationToken);
        var options = new JsonSerializerOptions();
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());
        return JsonSerializer.Deserialize<CanvasDocument>(json, options) ?? new CanvasDocument();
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
        var relativePath = _pathService.ToRelative(path);
        snapshot.AssetPath = relativePath;

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
        };
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());

        var json = JsonSerializer.Serialize(page.Document, options);

        var destination = _pathService.ToAbsolute(relativePath);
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

        var relativePath = _pathService.ToRelative(snapshot.AssetPath);
        snapshot.AssetPath = relativePath;

        var source = _pathService.ToAbsolute(relativePath);
        var json = File.ReadAllText(source);
        var options = new JsonSerializerOptions();
        options.TypeInfoResolverChain.Insert(0, new DefaultJsonTypeInfoResolver());
        return JsonSerializer.Deserialize<CanvasDocument>(json, options) ?? new CanvasDocument();
    }
}
