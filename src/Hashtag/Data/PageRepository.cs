using System;
using System.Collections.Generic;
using System.Linq;
using Hashtag.Domain;
using LiteDB;

namespace Hashtag.Data;

public class PageRepository : IPageRepository
{
    private readonly LiteDbContext _context;
    private readonly ILiteCollection<Page> _collection;

    public PageRepository(LiteDbContext context)
    {
        _context = context;
        _collection = context.GetCollection<Page>("pages");
        _collection.EnsureIndex(p => p.NotebookId);
    }

    public IEnumerable<Page> GetByNotebook(Guid notebookId)
    {
        return _collection
            .Find(p => p.NotebookId == notebookId)
            .Select(Normalize)
            .OrderBy(p => p.Index)
            .ToArray();
    }

    public Page? Get(Guid id)
    {
        var page = _collection.FindById(id);
        return page is null ? null : Normalize(page);
    }

    public Page Add(Page page)
    {
        var normalized = Normalize(page);
        _collection.Insert(normalized);
        return normalized;
    }

    public void Update(Page page)
    {
        _collection.Update(Normalize(page));
    }

    public void Delete(Guid id)
    {
        _collection.Delete(id);
    }

    private static Page Normalize(Page page)
    {
        if (page.Document is null)
        {
            page.Document = new CanvasDocument();
        }

        if (page.Document.Settings is null)
        {
            page.Document.Settings = new CanvasSettings();
        }

        return page;
    }
}
