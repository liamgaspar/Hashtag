using System;
using System.Collections.Generic;
using LiteDB;

namespace Hashtag.Domain;

/// <summary>
/// Represents a notebook that groups pages together.
/// </summary>
[BsonIgnoreExtraElements]
public class Notebook
{
    private readonly List<Guid> _pageIds = new();

    public Notebook()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    [BsonId]
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? CoverImagePath { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public IReadOnlyList<Guid> PageIds => _pageIds;

    [BsonField("pages")]
    public List<Guid> PageIdsWritable
    {
        get => new(_pageIds);
        set
        {
            _pageIds.Clear();
            if (value is null)
            {
                return;
            }

            _pageIds.AddRange(value);
        }
    }

    public string[] Tags { get; set; } = Array.Empty<string>();

    public void AddPage(Page page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!_pageIds.Contains(page.Id))
        {
            _pageIds.Add(page.Id);
            Touch();
        }
    }

    public void RemovePage(Guid pageId)
    {
        if (_pageIds.Remove(pageId))
        {
            Touch();
        }
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name cannot be empty", nameof(name));
        }

        Name = name.Trim();
        Touch();
    }

    public void UpdateCover(string? coverImagePath)
    {
        CoverImagePath = coverImagePath;
        Touch();
    }

    public void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
