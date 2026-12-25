using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Macaron.Switchboard;

internal sealed partial class GateCore
{
    #region Types
    internal readonly struct Bounds
    {
        #region Fields
        private readonly int _minimum;
        private readonly int _maximum;
        #endregion

        #region Constructors
        internal Bounds(int minimum, int maximum)
        {
            _minimum = minimum;
            _maximum = maximum;
        }
        #endregion

        #region Methods
        internal bool Contains(int onCount)
        {
            return _minimum <= onCount && onCount <= _maximum;
        }
        #endregion
    }

    private sealed class Port : ISwitchable
    {
        #region Fields
        private readonly GateCore _core;
        private bool _isOn;
        #endregion

        #region Constructors
        internal Port(GateCore core, bool initialState)
        {
            _core = core;
            _isOn = initialState;
        }
        #endregion

        #region ISwitchable
        public void SetOn(bool isOn)
        {
            using var scope = _core._operation.Enter();

            if (_isOn == isOn)
            {
                return;
            }

            _isOn = isOn;
            _core.UpdateCount(isOn);
        }
        #endregion
    }
    #endregion

    #region Static
    internal static ImmutableArray<ISwitchable> Create(
        ISwitchable target,
        Bounds bounds,
        int portCount,
        bool initialState,
        ImmutableArray<bool> initialStates
    )
    {
        if (portCount == 0)
        {
            target.SetOn(isOn: bounds.Contains(onCount: 0));

            return ImmutableArray<ISwitchable>.Empty;
        }

        var core = new GateCore(target, bounds);
        var ports = new ISwitchable[portCount];

        for (var index = 0; index < portCount; index++)
        {
            var isOn = initialStates.IsDefault ? initialState : initialStates[index];

            ports[index] = core.CreatePort(initialState: isOn);
        }

        core.ApplyInitialState();

        // 배열을 공유하므로 반환 후에는 포트 배열의 요소를 교체하지 않는다.
        return ImmutableCollectionsMarshal.AsImmutableArray(ports);
    }
    #endregion

    #region Fields
    private readonly ISwitchable _target;
    private readonly Bounds _bounds;
    private OperationState _operation;
    private int _onCount;
    #endregion

    #region Constructors
    private GateCore(ISwitchable target, Bounds bounds)
    {
        _target = target;
        _bounds = bounds;
    }
    #endregion

    #region Methods
    private Port CreatePort(bool initialState)
    {
        var port = new Port(core: this, initialState);

        if (initialState)
        {
            _onCount++;
        }

        return port;
    }

    private void ApplyInitialState()
    {
        var isOn = _bounds.Contains(onCount: _onCount);

        _target.SetOn(isOn);
    }

    private void UpdateCount(bool isOn)
    {
        var previousOutput = _bounds.Contains(onCount: _onCount);

        _onCount += isOn ? 1 : -1;

        var nextOutput = _bounds.Contains(onCount: _onCount);

        if (previousOutput == nextOutput)
        {
            return;
        }

        try
        {
            _target.SetOn(isOn: nextOutput);
        }
        catch
        {
            _operation.Fail();

            throw;
        }
    }
    #endregion
}
