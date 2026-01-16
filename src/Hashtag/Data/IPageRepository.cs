using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hashtag.Domain;

namespace Hashtag.Data;

public interface IPageRepository
{
    // Synchronous methods
    IEnumerable<Page> GetByNotebook(Guid notebookId);
    Page? Get(Guid id);
    Page Add(Page page);
    void Update(Page page);
    void Delete(Guid id);

    // Asynchronous methods
    Task<IEnumerable<Page>> GetByNotebookAsync(Guid notebookId, CancellationToken cancellationToken = default);
    Task<Page?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Page> AddAsync(Page page, CancellationToken cancellationToken = default);
    Task UpdateAsync(Page page, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
