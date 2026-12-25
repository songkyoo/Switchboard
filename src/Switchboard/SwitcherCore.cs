using System.Collections.Immutable;

namespace Macaron.Switchboard;

internal struct SwitcherCore<T> where T : class
{
    #region Static
    private static void ValidateIndex(ImmutableArray<T> items, int index, string paramName)
    {
        if ((uint)index >= (uint)items.Length)
        {
            throw new ArgumentOutOfRangeException(paramName);
        }
    }
    #endregion

    #region Fields
    internal OperationState Operation;

    private readonly ImmutableArray<T> _items;
    private readonly Action<T, bool> _setOn;
    private int? _selectedIndex;
    #endregion

    #region Properties
    internal readonly ImmutableArray<T> Items
    {
        get
        {
            Operation.CheckRead();

            return _items;
        }
    }

    internal readonly int? SelectedIndex
    {
        get
        {
            Operation.CheckRead();

            return _selectedIndex;
        }
    }

    internal readonly T? Selected => SelectedIndex is { } index ? _items[index] : null;
    #endregion

    #region Constructors
    internal SwitcherCore(ImmutableArray<T> items, Action<T, bool> setOn, int? initialIndex)
    {
        items.ThrowIfDefault(nameof(items));

        if (initialIndex is { } index)
        {
            ValidateIndex(items, index, paramName: nameof(initialIndex));
        }

        _items = items;
        _setOn = setOn;
        _selectedIndex = initialIndex;
        Operation = OperationState.Idle;

        for (var itemIndex = 0; itemIndex < items.Length; itemIndex++)
        {
            if (itemIndex != initialIndex)
            {
                setOn(items[itemIndex], false);
            }
        }

        if (initialIndex is { } selectedIndex)
        {
            setOn(items[selectedIndex], true);
        }
    }
    #endregion

    #region Methods
    internal readonly bool IsSelected(int index)
    {
        ValidateIndex(index);

        return index == SelectedIndex;
    }

    internal readonly bool IsSelected(T item)
    {
        return Selected is { } selected && ReferenceEquals(selected, item);
    }

    internal readonly void ValidateIndex(int index)
    {
        ValidateIndex(items: Items, index, paramName: nameof(index));
    }

    internal readonly int RequireIndex(T item)
    {
        var index = FindIndex(item);

        if (index < 0)
        {
            throw new ArgumentException(message: "The item is not registered.", paramName: nameof(item));
        }

        return index;
    }

    internal readonly int FindIndex(T item)
    {
        var items = Items;

        for (var index = 0; index < items.Length; index++)
        {
            if (ReferenceEquals(items[index], item))
            {
                return index;
            }
        }

        return -1;
    }

    internal void Select(int? index)
    {
        if (_selectedIndex == index)
        {
            return;
        }

        var previousIndex = _selectedIndex;

        // 이전 항목을 끄는 콜백에서도 새 선택을 조회할 수 있어야 한다.
        _selectedIndex = index;

        try
        {
            if (previousIndex.HasValue)
            {
                _setOn(_items[previousIndex.Value], false);
            }

            if (index.HasValue)
            {
                _setOn(_items[index.Value], true);
            }
        }
        catch
        {
            Operation.Fail();

            throw;
        }
    }
    #endregion
}
