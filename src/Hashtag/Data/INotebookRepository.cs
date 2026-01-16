using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hashtag.Domain;

namespace Hashtag.Data;

public interface INotebookRepository
{
    // Synchronous methods
    IEnumerable<Notebook> GetAll();
    Notebook? Get(Guid id);
    Notebook Add(Notebook notebook);
    void Update(Notebook notebook);
    void Delete(Guid id);

    // Asynchronous methods
    Task<IEnumerable<Notebook>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Notebook?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Notebook> AddAsync(Notebook notebook, CancellationToken cancellationToken = default);
    Task UpdateAsync(Notebook notebook, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
