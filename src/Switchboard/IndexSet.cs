namespace Macaron.Switchboard;

internal struct IndexSet
{
    #region Constants
    private const int WordSize = 64;
    #endregion

    #region Fields
    private ulong _first;
    private readonly ulong[]? _remaining;
    #endregion

    #region Constructors
    internal IndexSet(int capacity)
    {
        _first = 0;
        _remaining = capacity > WordSize
            ? new ulong[(capacity - 1) / WordSize]
            : null;
    }
    #endregion

    #region Methods
    internal readonly bool Contains(int index)
    {
        var word = GetWord(wordIndex: index / WordSize);
        var bit = 1UL << (index % WordSize);

        return (word & bit) != 0;
    }

    internal bool Add(int index)
    {
        return Update(index, add: true);
    }

    internal bool Remove(int index)
    {
        return Update(index, add: false);
    }

    internal readonly int? FindFirst(int startIndex)
    {
        var wordIndex = startIndex / WordSize;
        var lastWordIndex = _remaining?.Length ?? 0;

        // 검색을 시작하는 워드에서만 startIndex보다 앞선 비트를 제외한다.
        var mask = ulong.MaxValue << (startIndex % WordSize);

        for (; wordIndex <= lastWordIndex; wordIndex++)
        {
            var word = GetWord(wordIndex) & mask;

            mask = ulong.MaxValue;

            if (word == 0)
            {
                continue;
            }

            var index = wordIndex * WordSize;

            while ((word & 1UL) == 0)
            {
                word >>= 1;
                index += 1;
            }

            return index;
        }

        return null;
    }

    internal void Clear()
    {
        _first = 0;

        if (_remaining != null)
        {
            Array.Clear(array: _remaining, index: 0, length: _remaining.Length);
        }
    }

    private readonly ulong GetWord(int wordIndex)
    {
        return wordIndex == 0 ? _first : _remaining![wordIndex - 1];
    }

    private bool Update(int index, bool add)
    {
        var wordIndex = index / WordSize;
        var bit = 1UL << (index % WordSize);
        ref var word = ref (wordIndex == 0 ? ref _first : ref _remaining![wordIndex - 1]);
        var previousWord = word;

        word = add ? word | bit : word & ~bit;

        return word != previousWord;
    }
    #endregion
}
