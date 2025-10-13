using System;
using System.Collections.Generic;
using System.Linq;
using Hashtag.Domain;
using LiteDB;

namespace Hashtag.Data;

public class NotebookRepository : INotebookRepository
{
    private readonly LiteDbContext _context;
    private readonly ILiteCollection<Notebook> _collection;

    public NotebookRepository(LiteDbContext context)
    {
        _context = context;
        _collection = context.GetCollection<Notebook>("notebooks");
        _collection.EnsureIndex(n => n.Name);
    }

    public IEnumerable<Notebook> GetAll()
    {
        return _collection.FindAll().OrderByDescending(n => n.UpdatedAt).ToArray();
    }

    public Notebook? Get(Guid id) => _collection.FindById(id);

    public Notebook Add(Notebook notebook)
    {
        _collection.Insert(notebook);
        return notebook;
    }

    public void Update(Notebook notebook)
    {
        _collection.Update(notebook);
    }

    public void Delete(Guid id)
    {
        _collection.Delete(id);
    }
}
