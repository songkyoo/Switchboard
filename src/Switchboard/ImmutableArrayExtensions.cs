using System.Collections.Immutable;

namespace Macaron.Switchboard;

internal static class ImmutableArrayExtensions
{
    internal static void ThrowIfDefault<T>(this ImmutableArray<T> items, string paramName)
    {
        if (items.IsDefault)
        {
            throw new ArgumentException(message: "The array must be initialized.", paramName);
        }
    }
}
