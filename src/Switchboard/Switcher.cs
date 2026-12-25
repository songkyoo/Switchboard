using System.Collections.Immutable;

namespace Macaron.Switchboard;

public sealed class Switcher<T>(
    ImmutableArray<T> items,
    Action<T, bool> setOn,
    int? initialIndex = null
)
    where T : class
{
    #region Fields
    private SwitcherCore<T> _core = new(items, setOn, initialIndex);
    #endregion

    #region Properties
    public ImmutableArray<T> Items => _core.Items;
    public T? Selected => _core.Selected;
    public int? SelectedIndex => _core.SelectedIndex;
    #endregion

    #region Methods
    public bool IsSelected(int index)
    {
        return _core.IsSelected(index);
    }

    public bool IsSelected(T item)
    {
        return _core.IsSelected(item);
    }

    public void Select(int index)
    {
        using var scope = _core.Operation.Enter();
        _core.ValidateIndex(index);

        _core.Select(index);
    }

    public void Select(T item)
    {
        using var scope = _core.Operation.Enter();
        var index = _core.RequireIndex(item);

        _core.Select(index);
    }

    public void ClearSelection()
    {
        using var scope = _core.Operation.Enter();

        _core.Select(index: null);
    }
    #endregion
}
