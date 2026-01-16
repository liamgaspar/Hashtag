using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Hashtag.Data;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class ZipService : IZipService
{
    private readonly INotebookRepository _notebookRepository;
    private readonly IPageRepository _pageRepository;
    private readonly IPathService _pathService;

    public ZipService(INotebookRepository notebookRepository, IPageRepository pageRepository, IPathService pathService)
    {
        _notebookRepository = notebookRepository;
        _pageRepository = pageRepository;
        _pathService = pathService;
    }

    public Task ExportNotebookAsync(Guid notebookId, string destination, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ExportNotebook(notebookId, destination), cancellationToken);
    }

    public Task<Guid> ImportNotebookAsync(string source, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ImportNotebook(source), cancellationToken);
    }

    public void ExportNotebook(Guid notebookId, string destination)
    {
        var notebook = _notebookRepository.Get(notebookId) ?? throw new InvalidOperationException("Notebook not found");
        var pages = _pageRepository.GetByNotebook(notebookId).ToArray();

        var assetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var coverPath = NormalizeAndCollect(notebook.CoverImagePath, assetPaths);
        var notebookNeedsUpdate = false;

        if (!string.IsNullOrEmpty(coverPath) && !string.Equals(coverPath, notebook.CoverImagePath, StringComparison.Ordinal))
        {
            notebook.CoverImagePath = coverPath;
            notebookNeedsUpdate = true;
        }

        foreach (var page in pages)
        {
            var normalizedThumbnail = NormalizeAndCollect(page.ThumbnailPath, assetPaths);
            if (!string.IsNullOrWhiteSpace(normalizedThumbnail) && !string.Equals(normalizedThumbnail, page.ThumbnailPath, StringComparison.Ordinal))
            {
                page.ThumbnailPath = normalizedThumbnail;
            }

            var normalizedBackground = NormalizeAndCollect(page.BackgroundAssetPath, assetPaths);
            if (!string.IsNullOrWhiteSpace(normalizedBackground) && !string.Equals(normalizedBackground, page.BackgroundAssetPath, StringComparison.Ordinal))
            {
                page.BackgroundAssetPath = normalizedBackground;
            }

            foreach (var image in page.Document.Objects.OfType<ImageCanvasObject>())
            {
                if (string.IsNullOrWhiteSpace(image.AssetPath))
                {
                    continue;
                }

                var normalized = NormalizeAndCollect(image.AssetPath, assetPaths);
                if (!string.IsNullOrWhiteSpace(normalized) && !string.Equals(normalized, image.AssetPath, StringComparison.Ordinal))
                {
                    image.AssetPath = normalized;
                }
            }

            foreach (var snapshotPath in CollectSnapshotAssets(page.Id))
            {
                assetPaths.Add(snapshotPath);
            }
        }

        if (notebookNeedsUpdate)
        {
            _notebookRepository.Update(notebook);
        }

        using var zip = ZipFile.Open(destination, ZipArchiveMode.Create);

        var notebookEntry = zip.CreateEntry("notebook.json");
        using (var stream = notebookEntry.Open())
        {
            JsonSerializer.Serialize(stream, notebook, new JsonSerializerOptions { WriteIndented = true });
        }

        foreach (var page in pages)
        {
            var entry = zip.CreateEntry($"pages/{page.Id}.json");
            using var stream = entry.Open();
            JsonSerializer.Serialize(stream, page, new JsonSerializerOptions { WriteIndented = true });
        }

        foreach (var asset in assetPaths)
        {
            var absolute = _pathService.ToAbsolute(asset);
            if (!File.Exists(absolute))
            {
                throw new InvalidOperationException($"Missing asset '{asset}' while exporting notebook.");
            }

            var entryPath = $"assets/{asset.Replace(Path.DirectorySeparatorChar, '/')}";
            zip.CreateEntryFromFile(absolute, entryPath, CompressionLevel.Fastest);
        }

        AddVaultMetadata(zip);
    }

    public Guid ImportNotebook(string source)
    {
        using var archive = ZipFile.OpenRead(source);
        var notebookEntry = archive.GetEntry("notebook.json") ?? throw new InvalidOperationException("Invalid archive");

        Notebook? notebook;
        using (var stream = notebookEntry.Open())
        {
            notebook = JsonSerializer.Deserialize<Notebook>(stream);
        }

        if (notebook is null)
        {
            throw new InvalidOperationException("Unable to deserialize notebook");
        }

        notebook.Id = Guid.NewGuid();
        notebook.PageIdsWritable = new List<Guid>();
        notebook.CreatedAt = DateTime.UtcNow;
        notebook.UpdatedAt = DateTime.UtcNow;

        var assetEntries = archive.Entries
            .Where(e => e.FullName.StartsWith("assets/", StringComparison.OrdinalIgnoreCase))
            .Select(e => new
            {
                Entry = e,
                RelativePath = NormalizeArchivePath(e.FullName.Substring("assets/".Length))
            })
            .Where(x => !string.IsNullOrEmpty(x.RelativePath))
            .GroupBy(x => x.RelativePath!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Entry, StringComparer.OrdinalIgnoreCase);

        var restoredAssets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pageIdMap = new Dictionary<Guid, Guid>();
        var pagesToImport = new List<Page>();

        foreach (var entry in archive.Entries.Where(e => e.FullName.StartsWith("pages/", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = entry.Open();
            var page = JsonSerializer.Deserialize<Page>(stream);
            if (page is null)
            {
                continue;
            }

            pageIdMap[page.Id] = Guid.NewGuid();
            pagesToImport.Add(page);
        }

        RestoreVaultMetadata(archive);

        if (!string.IsNullOrEmpty(notebook.CoverImagePath))
        {
            notebook.CoverImagePath = RestoreAsset(
                notebook.CoverImagePath,
                "notebook cover",
                assetEntries,
                restoredAssets,
                fileName => _pathService.CreateAssetPath(fileName));
        }

        _notebookRepository.Add(notebook);

        foreach (var page in pagesToImport)
        {
            var originalId = page.Id;
            page.Id = pageIdMap[originalId];
            page.NotebookId = notebook.Id;

            if (!string.IsNullOrWhiteSpace(page.ThumbnailPath))
            {
                page.ThumbnailPath = RestoreAsset(
                    page.ThumbnailPath,
                    $"thumbnail for page '{page.Title}'",
                    assetEntries,
                    restoredAssets,
                    _ => _pathService.CreateThumbnailPath(page.Id));
            }

            if (!string.IsNullOrWhiteSpace(page.BackgroundAssetPath))
            {
                page.BackgroundAssetPath = RestoreAsset(
                    page.BackgroundAssetPath,
                    $"background for page '{page.Title}'",
                    assetEntries,
                    restoredAssets,
                    fileName => _pathService.CreateAssetPath(fileName));
            }

            foreach (var image in page.Document.Objects.OfType<ImageCanvasObject>())
            {
                if (string.IsNullOrWhiteSpace(image.AssetPath))
                {
                    continue;
                }

                image.AssetPath = RestoreAsset(
                    image.AssetPath,
                    $"image on page '{page.Title}'",
                    assetEntries,
                    restoredAssets,
                    fileName => _pathService.CreateAssetPath(fileName));
            }

            _pageRepository.Add(page);
            notebook.AddPage(page);
        }

        RestoreSnapshotAssets(assetEntries, restoredAssets, pageIdMap);

        _notebookRepository.Update(notebook);

        return notebook.Id;
    }

    private string? NormalizeAndCollect(string? path, ISet<string> assets)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        var normalized = _pathService.ToRelative(path);
        if (!string.IsNullOrWhiteSpace(normalized) && !Path.IsPathRooted(normalized) && IsVaultRelative(normalized))
        {
            assets.Add(normalized);
        }

        return normalized;
    }

    private static string NormalizeSeparators(string path)
    {
        return path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
    }

    private static string NormalizeArchivePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        return NormalizeSeparators(path.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
    }

    private IEnumerable<string> CollectSnapshotAssets(Guid pageId)
    {
        var vaultDirectory = _pathService.ToAbsolute("vault");
        if (!Directory.Exists(vaultDirectory))
        {
            yield break;
        }

        var prefix = $"snapshot_{pageId:N}_";
        foreach (var file in Directory.EnumerateFiles(vaultDirectory, $"{prefix}*.json", SearchOption.TopDirectoryOnly))
        {
            var normalized = _pathService.ToRelative(file);
            if (!string.IsNullOrWhiteSpace(normalized))
            {
                yield return NormalizeSeparators(normalized);
            }
        }
    }

    private string RestoreAsset(
        string originalPath,
        string context,
        IReadOnlyDictionary<string, ZipArchiveEntry> assetEntries,
        IDictionary<string, string> restoredAssets,
        Func<string, string> destinationFactory)
    {
        if (string.IsNullOrWhiteSpace(originalPath))
        {
            return originalPath;
        }

        var normalized = NormalizeSeparators(_pathService.ToRelative(originalPath));
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return normalized;
        }

        if (!assetEntries.TryGetValue(normalized, out var entry))
        {
            var fallback = Path.GetFileName(normalized);
            if (!string.IsNullOrEmpty(fallback) && assetEntries.TryGetValue(fallback, out var fallbackEntry))
            {
                entry = fallbackEntry;
                normalized = fallback;
            }
            else
            {
                throw new InvalidOperationException($"Archive is missing asset '{normalized}' required for {context}.");
            }
        }

        if (!restoredAssets.TryGetValue(normalized, out var mappedPath))
        {
            var destination = destinationFactory(fileName);
            var normalizedDestination = NormalizeSeparators(_pathService.ToRelative(destination));
            var absoluteDestination = _pathService.ToAbsolute(normalizedDestination);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteDestination)!);
            using var entryStream = entry.Open();
            using var fileStream = File.Create(absoluteDestination);
            entryStream.CopyTo(fileStream);
            mappedPath = normalizedDestination;
            restoredAssets[normalized] = mappedPath;
        }

        return mappedPath;
    }

    private void RestoreSnapshotAssets(
        IReadOnlyDictionary<string, ZipArchiveEntry> assetEntries,
        IDictionary<string, string> restoredAssets,
        IReadOnlyDictionary<Guid, Guid> pageIdMap)
    {
        foreach (var (assetKey, entry) in assetEntries)
        {
            var fileName = Path.GetFileName(assetKey);
            if (string.IsNullOrEmpty(fileName) || !fileName.StartsWith("snapshot_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            if (string.IsNullOrEmpty(nameWithoutExtension) || !nameWithoutExtension.StartsWith("snapshot_", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var remainder = nameWithoutExtension.Substring("snapshot_".Length);
            var separatorIndex = remainder.IndexOf('_');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var pageIdSpan = remainder.Substring(0, separatorIndex);
            if (!Guid.TryParseExact(pageIdSpan, "N", out var originalPageId))
            {
                continue;
            }

            if (!pageIdMap.TryGetValue(originalPageId, out var newPageId))
            {
                continue;
            }

            var snapshotName = remainder[(separatorIndex + 1)..];
            var destination = _pathService.CreateSnapshotPath(newPageId, snapshotName);
            var normalizedDestination = NormalizeSeparators(_pathService.ToRelative(destination));
            if (restoredAssets.ContainsKey(fileName))
            {
                continue;
            }

            var absoluteDestination = _pathService.ToAbsolute(normalizedDestination);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteDestination)!);
            using var entryStream = entry.Open();
            using var fileStream = File.Create(absoluteDestination);
            entryStream.CopyTo(fileStream);
            restoredAssets[assetKey] = normalizedDestination;
        }
    }

    private void AddVaultMetadata(ZipArchive archive)
    {
        var vaultDirectory = _pathService.ToAbsolute("vault");
        if (!Directory.Exists(vaultDirectory))
        {
            return;
        }

        var metadataFiles = new[] { "settings.json" };
        foreach (var metadata in metadataFiles)
        {
            var candidate = Path.Combine(vaultDirectory, metadata);
            if (!File.Exists(candidate))
            {
                continue;
            }

            archive.CreateEntryFromFile(candidate, $"vault/{metadata}", CompressionLevel.Fastest);
        }
    }

    private void RestoreVaultMetadata(ZipArchive archive)
    {
        var metadataEntry = archive.GetEntry("vault/settings.json");
        if (metadataEntry is null)
        {
            return;
        }

        var destination = _pathService.ToAbsolute("vault/settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        using var entryStream = metadataEntry.Open();
        using var fileStream = File.Create(destination);
        entryStream.CopyTo(fileStream);
    }
}
