using System;
using System.Collections.Generic;

namespace Hashtag.Domain;

/// <summary>
/// Maintains undo/redo stacks for canvas edits.
/// </summary>
public class CanvasHistory
{
    private readonly Stack<CanvasDocument> _undo = new();
    private readonly Stack<CanvasDocument> _redo = new();

    public event EventHandler? StateChanged;

    public void Capture(CanvasDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        _undo.Push(document.Clone());
        _redo.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public CanvasDocument? Undo(CanvasDocument current)
    {
        if (_undo.Count == 0)
        {
            return null;
        }

        _redo.Push(current.Clone());
        var restored = _undo.Pop();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return restored.Clone();
    }

    public CanvasDocument? Redo(CanvasDocument current)
    {
        if (_redo.Count == 0)
        {
            return null;
        }

        _undo.Push(current.Clone());
        var restored = _redo.Pop();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return restored.Clone();
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
