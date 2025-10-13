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
        return _collection.Find(p => p.NotebookId == notebookId).OrderBy(p => p.Index).ToArray();
    }

    public Page? Get(Guid id) => _collection.FindById(id);

    public Page Add(Page page)
    {
        _collection.Insert(page);
        return page;
    }

    public void Update(Page page)
    {
        _collection.Update(page);
    }

    public void Delete(Guid id)
    {
        _collection.Delete(id);
    }
}
