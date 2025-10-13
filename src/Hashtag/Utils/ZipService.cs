using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using Hashtag.Data;
using Hashtag.Domain;

namespace Hashtag.Utils;

public class ZipService
{
    private readonly INotebookRepository _notebookRepository;
    private readonly IPageRepository _pageRepository;
    private readonly PathService _pathService;

    public ZipService(INotebookRepository notebookRepository, IPageRepository pageRepository, PathService pathService)
    {
        _notebookRepository = notebookRepository;
        _pageRepository = pageRepository;
        _pathService = pathService;
    }

    public void ExportNotebook(Guid notebookId, string destination)
    {
        var notebook = _notebookRepository.Get(notebookId) ?? throw new InvalidOperationException("Notebook not found");
        var pages = _pageRepository.GetByNotebook(notebookId);

        using var zip = ZipFile.Open(destination, ZipArchiveMode.Create);
        if (!string.IsNullOrEmpty(notebook.CoverImagePath))
        {
            var normalizedCover = _pathService.NormalizeToRelative(notebook.CoverImagePath);
            if (!string.Equals(normalizedCover, notebook.CoverImagePath, StringComparison.Ordinal))
            {
                notebook.CoverImagePath = normalizedCover;
                _notebookRepository.Update(notebook);
            }

            var coverPath = _pathService.ResolveToAbsolute(notebook.CoverImagePath);
            if (File.Exists(coverPath))
            {
                var coverName = Path.GetFileName(coverPath);
                zip.CreateEntryFromFile(coverPath, $"assets/{coverName}", CompressionLevel.Fastest);
            }
        }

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
        notebook.CreatedAt = DateTime.UtcNow;
        notebook.UpdatedAt = DateTime.UtcNow;
        _notebookRepository.Add(notebook);

        var assetMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.StartsWith("assets/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var fileName = Path.GetFileName(entry.FullName);
            if (string.IsNullOrEmpty(fileName))
            {
                continue;
            }

            var destination = _pathService.CreateAssetPath(fileName);
            var resolvedDestination = _pathService.ResolveToAbsolute(destination);
            using var entryStream = entry.Open();
            using var fileStream = File.Create(resolvedDestination);
            entryStream.CopyTo(fileStream);
            assetMap[fileName] = destination;
        }

        if (!string.IsNullOrEmpty(notebook.CoverImagePath))
        {
            var normalizedCover = _pathService.NormalizeToRelative(notebook.CoverImagePath);
            if (!string.Equals(normalizedCover, notebook.CoverImagePath, StringComparison.Ordinal))
            {
                notebook.CoverImagePath = normalizedCover;
            }

            var key = Path.GetFileName(notebook.CoverImagePath);
            if (key is not null && assetMap.TryGetValue(key, out var mapped))
            {
                notebook.CoverImagePath = _pathService.NormalizeToRelative(mapped);
            }
            else
            {
                notebook.CoverImagePath = null;
            }
        }

        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.StartsWith("pages/", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            using var stream = entry.Open();
            var page = JsonSerializer.Deserialize<Page>(stream);
            if (page is null)
            {
                continue;
            }

            page.Id = Guid.NewGuid();
            page.NotebookId = notebook.Id;
            if (!string.IsNullOrWhiteSpace(page.ThumbnailPath))
            {
                page.ThumbnailPath = _pathService.NormalizeToRelative(page.ThumbnailPath);
            }
            foreach (var image in page.Document.Objects.OfType<ImageCanvasObject>())
            {
                var normalizedAsset = _pathService.NormalizeToRelative(image.AssetPath);
                if (!string.Equals(normalizedAsset, image.AssetPath, StringComparison.Ordinal))
                {
                    image.AssetPath = normalizedAsset;
                }

                var key = Path.GetFileName(image.AssetPath);
                if (key is not null && assetMap.TryGetValue(key, out var mapped))
                {
                    image.AssetPath = _pathService.NormalizeToRelative(mapped);
                }
                else
                {
                    image.AssetPath = string.Empty;
                }
            }
            _pageRepository.Add(page);
            notebook.AddPage(page);
        }

        _notebookRepository.Update(notebook);

        return notebook.Id;
    }
}
