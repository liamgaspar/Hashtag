using System;

namespace Hashtag.Domain;

/// <summary>
/// Metadata for a saved snapshot of a page document.
/// </summary>
public class Snapshot
{
    public Snapshot()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; set; }

    public Guid PageId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string? AssetPath { get; set; }
}
