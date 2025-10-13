using System;
using System.Collections.Generic;
using Hashtag.Domain;

namespace Hashtag.Data;

public interface IPageRepository
{
    IEnumerable<Page> GetByNotebook(Guid notebookId);

    Page? Get(Guid id);

    Page Add(Page page);

    void Update(Page page);

    void Delete(Guid id);
}
