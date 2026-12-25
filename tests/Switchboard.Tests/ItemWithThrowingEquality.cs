namespace Macaron.Switchboard.Tests;

internal sealed class ItemWithThrowingEquality : IEquatable<ItemWithThrowingEquality>
{
    #region Operators
    public static bool operator ==(ItemWithThrowingEquality? left, ItemWithThrowingEquality? right)
    {
        throw new InvalidOperationException();
    }

    public static bool operator !=(ItemWithThrowingEquality? left, ItemWithThrowingEquality? right)
    {
        throw new InvalidOperationException();
    }
    #endregion

    #region Overrides
    public override bool Equals(object? obj)
    {
        throw new InvalidOperationException();
    }

    public override int GetHashCode()
    {
        throw new InvalidOperationException();
    }
    #endregion

    #region IEquatable<ItemWithThrowingEquality> Interface
    public bool Equals(ItemWithThrowingEquality? other)
    {
        throw new InvalidOperationException();
    }
    #endregion
}
