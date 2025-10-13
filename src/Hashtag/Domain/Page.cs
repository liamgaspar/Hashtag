using System;
using System.Collections.Generic;
using LiteDB;

namespace Hashtag.Domain;

/// <summary>
/// Represents a single canvas page inside a notebook.
/// </summary>
public class Page
{
    public Page()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    [BsonId]
    public Guid Id { get; set; }

    public Guid NotebookId { get; set; }

    public string Title { get; set; } = string.Empty;

    public int Index { get; set; }

    public PageLayout Layout { get; set; } = PageLayout.Single;

    public string? ThumbnailPath { get; set; }

    public string? BackgroundAssetPath { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public CanvasDocument Document { get; set; } = new();

    public void Rename(string title)
    {
        Title = title;
        Touch();
    }

    public void Reorder(int index)
    {
        Index = index;
        Touch();
    }

    public void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
