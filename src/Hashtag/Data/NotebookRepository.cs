using System;
using System.Collections.Generic;
using System.Linq;
using Hashtag.Domain;
using Hashtag.Utils;
using LiteDB;

namespace Hashtag.Data;

public class NotebookRepository : INotebookRepository
{
    private readonly LiteDbContext _context;
    private readonly PathService _pathService;
    private readonly ILiteCollection<Notebook> _collection;

    public NotebookRepository(LiteDbContext context, PathService pathService)
    {
        _context = context;
        _pathService = pathService;
        _collection = context.GetCollection<Notebook>("notebooks");
        _collection.EnsureIndex(n => n.Name);
    }

    public IEnumerable<Notebook> GetAll()
    {
        return _collection
            .FindAll()
            .Select(NormalizeAfterLoad)
            .OrderByDescending(n => n.UpdatedAt)
            .ToArray();
    }

    public Notebook? Get(Guid id)
    {
        var notebook = _collection.FindById(id);
        return notebook is null ? null : NormalizeAfterLoad(notebook);
    }

    public Notebook Add(Notebook notebook)
    {
        var normalized = NormalizeForStorage(notebook);
        _collection.Insert(normalized);
        return normalized;
    }

    public void Update(Notebook notebook)
    {
        _collection.Update(NormalizeForStorage(notebook));
    }

    public void Delete(Guid id)
    {
        _collection.Delete(id);
    }

    private Notebook NormalizeForStorage(Notebook notebook)
    {
        if (!string.IsNullOrWhiteSpace(notebook.CoverImagePath))
        {
            notebook.CoverImagePath = _pathService.NormalizeToRelative(notebook.CoverImagePath);
        }

        return notebook;
    }

    private Notebook NormalizeAfterLoad(Notebook notebook)
    {
        var updated = false;

        if (!string.IsNullOrWhiteSpace(notebook.CoverImagePath))
        {
            var normalized = _pathService.NormalizeToRelative(notebook.CoverImagePath);
            if (!string.Equals(normalized, notebook.CoverImagePath, StringComparison.Ordinal))
            {
                notebook.CoverImagePath = normalized;
                updated = true;
            }
        }

        if (updated)
        {
            _collection.Update(notebook);
        }

        return notebook;
    }
}
