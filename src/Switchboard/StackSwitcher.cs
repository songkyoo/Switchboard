using System.Diagnostics.CodeAnalysis;

namespace Macaron.Switchboard;

public sealed class StackSwitcher<T>(
    Action<T, bool> setOn,
    int capacity = 0
)
    where T : class
{
    #region Fields
    private readonly List<T> _items = new(capacity);
    private OperationState _operation;
    #endregion

    #region Properties
    public int Count
    {
        get
        {
            _operation.CheckRead();

            return _items.Count;
        }
    }

    public T? Selected => Count == 0 ? null : _items[^1];
    #endregion

    #region Methods
    public bool Contains(T item)
    {
        _operation.CheckRead();

        return FindIndex(item) >= 0;
    }

    public bool IsSelected(T item)
    {
        return Selected is { } selected && ReferenceEquals(selected, item);
    }

    public void Push(T item)
    {
        using var scope = _operation.Enter();

        if (FindIndex(item) >= 0)
        {
            throw new InvalidOperationException("The stack already contains this item.");
        }

        AddToTop(item);
    }

    public void EnsureOnTop(T item)
    {
        using var scope = _operation.Enter();

        if (IsSelected(item))
        {
            return;
        }

        var index = FindIndex(item);

        if (index >= 0)
        {
            _items.RemoveAt(index);
        }

        AddToTop(item);
    }

    public T Pop()
    {
        using var scope = _operation.Enter();

        return PopCore() ?? throw new InvalidOperationException("The stack is empty.");
    }

    public bool TryPop([NotNullWhen(true)] out T? item)
    {
        using var scope = _operation.Enter();

        item = PopCore();

        return item != null;
    }

    public bool Remove(T item)
    {
        using var scope = _operation.Enter();
        var index = FindIndex(item);

        if (index < 0)
        {
            return false;
        }

        if (index == _items.Count - 1)
        {
            PopCore();
        }
        else
        {
            _items.RemoveAt(index);
        }

        return true;
    }

    public void Clear()
    {
        using var scope = _operation.Enter();
        var previous = Selected;

        _items.Clear();
        ApplySelection(previous);
    }

    private int FindIndex(T item)
    {
        for (var index = _items.Count - 1; index >= 0; index--)
        {
            if (ReferenceEquals(_items[index], item))
            {
                return index;
            }
        }

        return -1;
    }

    private void ApplySelection(T? previous)
    {
        var next = Selected;

        try
        {
            if (previous != null)
            {
                setOn(previous, false);
            }

            if (next != null)
            {
                setOn(next, true);
            }
        }
        catch
        {
            _operation.Fail();

            throw;
        }
    }

    private void AddToTop(T item)
    {
        var previous = Selected;

        _items.Add(item);
        ApplySelection(previous);
    }

    private T? PopCore()
    {
        var previous = Selected;

        if (previous == null)
        {
            return null;
        }

        _items.RemoveAt(index: _items.Count - 1);
        ApplySelection(previous);

        return previous;
    }
    #endregion
}
