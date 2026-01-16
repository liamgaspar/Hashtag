using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hashtag.Domain;
using Hashtag.Utils;
using LiteDB;

namespace Hashtag.Data;

public class NotebookRepository : INotebookRepository
{
    private readonly LiteDbContext _context;
    private readonly IPathService _pathService;
    private readonly ILiteCollection<Notebook> _collection;

    public NotebookRepository(LiteDbContext context, IPathService pathService)
    {
        _context = context;
        _pathService = pathService;
        _collection = context.GetCollection<Notebook>("notebooks");
        _collection.EnsureIndex(n => n.Name);
    }

    // Synchronous methods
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

    // Asynchronous methods (LiteDB doesn't support async natively, so we wrap in Task.Run)
    public Task<IEnumerable<Notebook>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => GetAll(), cancellationToken);
    }

    public Task<Notebook?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Get(id), cancellationToken);
    }

    public Task<Notebook> AddAsync(Notebook notebook, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Add(notebook), cancellationToken);
    }

    public Task UpdateAsync(Notebook notebook, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Update(notebook), cancellationToken);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Delete(id), cancellationToken);
    }

    private Notebook NormalizeForStorage(Notebook notebook)
    {
        if (!string.IsNullOrWhiteSpace(notebook.CoverImagePath))
        {
            notebook.CoverImagePath = _pathService.ToRelative(notebook.CoverImagePath);
        }

        return notebook;
    }

    private Notebook NormalizeAfterLoad(Notebook notebook)
    {
        var updated = false;

        if (!string.IsNullOrWhiteSpace(notebook.CoverImagePath))
        {
            var normalized = _pathService.ToRelative(notebook.CoverImagePath);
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
