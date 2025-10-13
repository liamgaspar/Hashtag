using System;
using System.Collections.Generic;
using System.Linq;
using Hashtag.Domain;
using Hashtag.Utils;
using LiteDB;

namespace Hashtag.Data;

public class PageRepository : IPageRepository
{
    private readonly LiteDbContext _context;
    private readonly PathService _pathService;
    private readonly ILiteCollection<Page> _collection;

    public PageRepository(LiteDbContext context, PathService pathService)
    {
        _context = context;
        _pathService = pathService;
        _collection = context.GetCollection<Page>("pages");
        _collection.EnsureIndex(p => p.NotebookId);
    }

    public IEnumerable<Page> GetByNotebook(Guid notebookId)
    {
        return _collection
            .Find(p => p.NotebookId == notebookId)
            .Select(NormalizeAfterLoad)
            .OrderBy(p => p.Index)
            .ToArray();
    }

    public Page? Get(Guid id)
    {
        var page = _collection.FindById(id);
        return page is null ? null : NormalizeAfterLoad(page);
    }

    public Page Add(Page page)
    {
        var normalized = NormalizeForStorage(page);
        _collection.Insert(normalized);
        return normalized;
    }

    public void Update(Page page)
    {
        _collection.Update(NormalizeForStorage(page));
    }

    public void Delete(Guid id)
    {
        _collection.Delete(id);
    }

    private Page NormalizeForStorage(Page page)
    {
        Prepare(page);
        NormalizePaths(page);
        return page;
    }

    private Page NormalizeAfterLoad(Page page)
    {
        Prepare(page);
        if (NormalizePaths(page))
        {
            _collection.Update(page);
        }

        return page;
    }

    private static void Prepare(Page page)
    {
        if (page.Document is null)
        {
            page.Document = new CanvasDocument();
        }

        if (page.Document.Settings is null)
        {
            page.Document.Settings = new CanvasSettings();
        }
    }

    private bool NormalizePaths(Page page)
    {
        var updated = false;

        if (!string.IsNullOrWhiteSpace(page.ThumbnailPath))
        {
            var normalizedThumb = _pathService.NormalizeToRelative(page.ThumbnailPath);
            if (!string.Equals(normalizedThumb, page.ThumbnailPath, StringComparison.Ordinal))
            {
                page.ThumbnailPath = normalizedThumb;
                updated = true;
            }
        }

        if (!string.IsNullOrWhiteSpace(page.BackgroundAssetPath))
        {
            var normalizedBackground = _pathService.NormalizeToRelative(page.BackgroundAssetPath);
            if (!string.Equals(normalizedBackground, page.BackgroundAssetPath, StringComparison.Ordinal))
            {
                page.BackgroundAssetPath = normalizedBackground;
                updated = true;
            }
        }

        foreach (var image in page.Document.Objects.OfType<ImageCanvasObject>())
        {
            if (string.IsNullOrWhiteSpace(image.AssetPath))
            {
                continue;
            }

            var normalizedAsset = _pathService.NormalizeToRelative(image.AssetPath);
            if (!string.Equals(normalizedAsset, image.AssetPath, StringComparison.Ordinal))
            {
                image.AssetPath = normalizedAsset;
                updated = true;
            }
        }

        return updated;
    }
}
