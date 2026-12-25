using System.Collections.Immutable;

namespace Macaron.Switchboard;

public static partial class GateFactoryExtensions
{
    public static ImmutableArray<ISwitchable> WithInitialStates(
        this GateFactory<Gate.Unspecified> factory,
        ImmutableArray<bool> initialStates
    )
    {
        initialStates.ThrowIfDefault(nameof(initialStates));

        return factory.Build(portCount: initialStates.Length, initialStates);
    }
}
