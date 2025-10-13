using System;
using System.Collections.Generic;
using Hashtag.Domain;

namespace Hashtag.Data;

public interface INotebookRepository
{
    IEnumerable<Notebook> GetAll();

    Notebook? Get(Guid id);

    Notebook Add(Notebook notebook);

    void Update(Notebook notebook);

    void Delete(Guid id);
}
