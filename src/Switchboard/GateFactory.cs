using System.Collections.Immutable;

namespace Macaron.Switchboard;

public readonly partial struct GateFactory<TInitialState>
{
    #region Fields
    private readonly int _minimum;
    private readonly int _maximum;
    private readonly bool _initialState;
    #endregion

    #region Properties
    private ISwitchable Target => field ?? throw new InvalidOperationException("Create a factory through Gate first.");
    #endregion

    #region Constructors
    internal GateFactory(ISwitchable target, int minimum, int maximum, bool initialState)
    {
        Target = target;
        _minimum = minimum;
        _maximum = maximum;
        _initialState = initialState;
    }
    #endregion

    #region Methods
    public ImmutableArray<ISwitchable> CreatePorts(int portCount)
    {
        return Build(portCount, initialStates: default);
    }

    internal ImmutableArray<ISwitchable> Build(int portCount, ImmutableArray<bool> initialStates)
    {
        var target = Target;

        if (portCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(portCount));
        }

        return GateCore.Create(
            target,
            bounds: GetBounds(portCount),
            portCount,
            initialState: _initialState,
            initialStates
        );
    }

    private GateCore.Bounds GetBounds(int portCount)
    {
        var minimum = _minimum == Gate.UsePortCount ? portCount : _minimum;
        var maximum = _maximum == Gate.UsePortCount ? portCount : _maximum;

        return new GateCore.Bounds(minimum, maximum);
    }
    #endregion
}
