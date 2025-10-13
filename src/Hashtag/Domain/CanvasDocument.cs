using System;
using System.Collections.Generic;
using System.Linq;

namespace Hashtag.Domain;

/// <summary>
/// Represents the contents of a page canvas.
/// </summary>
public class CanvasDocument
{
    private readonly List<CanvasObject> _objects = new();

    public IReadOnlyList<CanvasObject> Objects => _objects;

    public List<CanvasObject> ObjectsWritable
    {
        get => new(_objects);
        set
        {
            _objects.Clear();
            if (value is null)
            {
                return;
            }

            _objects.AddRange(value);
        }
    }

    public CanvasSettings Settings { get; set; } = new();

    public CanvasDocument Clone()
    {
        var copy = new CanvasDocument
        {
            Settings = Settings with { }
        };

        copy._objects.AddRange(_objects.Select(o => o.Clone()));
        return copy;
    }

    public void Clear()
    {
        _objects.Clear();
    }

    public void Add(CanvasObject canvasObject)
    {
        ArgumentNullException.ThrowIfNull(canvasObject);
        _objects.Add(canvasObject);
        SortByZIndex();
    }

    public void Remove(Guid id)
    {
        _objects.RemoveAll(o => o.Id == id);
    }

    public CanvasObject? Find(Guid id) => _objects.FirstOrDefault(o => o.Id == id);

    public void SortByZIndex()
    {
        _objects.Sort((a, b) => a.ZIndex.CompareTo(b.ZIndex));
    }
}
