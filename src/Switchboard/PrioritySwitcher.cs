using System.Collections.Immutable;

namespace Macaron.Switchboard;

public sealed class PrioritySwitcher<T>(
    ImmutableArray<T> items,
    Action<T, bool> setOn
)
    where T : class
{
    #region Fields
    private SwitcherCore<T> _core = new(items, setOn, initialIndex: null);
    private IndexSet _requests = new(capacity: items.Length);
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

    public bool IsRequested(int index)
    {
        _core.ValidateIndex(index);

        return _requests.Contains(index);
    }

    public bool IsRequested(T item)
    {
        var index = _core.FindIndex(item);

        return index >= 0 && _requests.Contains(index);
    }

    public void Request(int index)
    {
        SetRequested(index, isRequested: true);
    }

    public void Request(T item)
    {
        SetRequested(item, isRequested: true);
    }

    public void Withdraw(int index)
    {
        SetRequested(index, isRequested: false);
    }

    public void Withdraw(T item)
    {
        SetRequested(item, isRequested: false);
    }

    public void SetRequested(int index, bool isRequested)
    {
        using var scope = _core.Operation.Enter();
        _core.ValidateIndex(index);

        UpdateRequest(index, isRequested);
    }

    public void SetRequested(T item, bool isRequested)
    {
        using var scope = _core.Operation.Enter();
        var index = _core.RequireIndex(item);

        UpdateRequest(index, isRequested);
    }

    public void ClearRequests()
    {
        using var scope = _core.Operation.Enter();

        _requests.Clear();
        _core.Select(index: null);
    }

    public ISwitchable CreatePort(int index)
    {
        _core.ValidateIndex(index);

        return CreateRequestPort(index);
    }

    public ISwitchable CreatePort(T item)
    {
        var index = _core.RequireIndex(item);

        return CreateRequestPort(index);
    }

    private void UpdateRequest(int index, bool isRequested)
    {
        var selectedIndex = _core.SelectedIndex;

        if (isRequested)
        {
            var added = _requests.Add(index);

            if (added && (selectedIndex == null || index < selectedIndex))
            {
                _core.Select(index);
            }

            return;
        }

        var removed = _requests.Remove(index);

        if (removed && selectedIndex == index)
        {
            // 선택한 항목보다 우선순위가 높은 요청은 남아 있을 수 없다.
            var nextIndex = _requests.FindFirst(startIndex: index + 1);

            _core.Select(index: nextIndex);
        }
    }

    private ISwitchable CreateRequestPort(int index)
    {
        return Switchable.Of(
            target: (switcher: this, index),
            setOn: static (port, isOn) => port.switcher.SetRequested(index: port.index, isRequested: isOn)
        );
    }
    #endregion
}
