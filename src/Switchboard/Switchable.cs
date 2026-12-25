using System.Collections.Immutable;

namespace Macaron.Switchboard;

public static partial class Switchable
{
    #region Types
    private sealed class EmptyImpl : ISwitchable
    {
        #region ISwitchable Interface
        public void SetOn(bool isOn) { }
        #endregion
    }

    private sealed class Adapter<T> : ISwitchable
        where T : notnull
    {
        #region Fields
        private readonly T _target;
        private readonly Action<T, bool> _setOn;
        private OperationState _operation;
        #endregion

        #region Constructors
        internal Adapter(T target, Action<T, bool> setOn)
        {
            _target = target;
            _setOn = setOn;
        }
        #endregion

        #region ISwitchable Inteface
        public void SetOn(bool isOn)
        {
            using var scope = _operation.Enter();

            try
            {
                _setOn(_target, isOn);
            }
            catch
            {
                _operation.Fail();

                throw;
            }
        }
        #endregion
    }

    private sealed class DistinctImpl : ISwitchable
    {
        #region Fields
        private readonly ISwitchable _target;
        private OperationState _operation;
        private bool _lastInput;
        #endregion

        #region Constructors
        internal DistinctImpl(ISwitchable target, bool initialState)
        {
            _target = target;
            _lastInput = initialState;
        }
        #endregion

        #region ISwitchable Interface
        public void SetOn(bool isOn)
        {
            using var scope = _operation.Enter();

            if (_lastInput == isOn)
            {
                return;
            }

            _lastInput = isOn;

            try
            {
                _target.SetOn(isOn);
            }
            catch
            {
                _operation.Fail();

                throw;
            }
        }
        #endregion
    }
    #endregion

    #region Static
    public static readonly ISwitchable Empty = new EmptyImpl();
    public static readonly Action<ISwitchable, bool> SetOn = static (target, isOn) => target.SetOn(isOn);

    public static ISwitchable Of<T>(T target, Action<T, bool> setOn) where T : notnull
    {
        return new Adapter<T>(target, setOn);
    }

    public static ISwitchable Of(Action<bool> setOn)
    {
        return Of(target: setOn, setOn: static (apply, isOn) => apply(isOn));
    }

    public static ISwitchable Of(Action on, Action off)
    {
        return Of(
            target: (on, off),
            setOn: static (actions, isOn) =>
            {
                var apply = isOn ? actions.on : actions.off;

                apply();
            }
        );
    }

    public static ISwitchable Of<T>(T target, Action<T> on, Action<T> off) where T : notnull
    {
        return Of(
            target: (target, on, off),
            setOn: static (actions, isOn) =>
            {
                var apply = isOn ? actions.on : actions.off;

                apply(actions.target);
            }
        );
    }

    public static ISwitchable Invert(this ISwitchable target)
    {
        return Of(target, setOn: static (output, isOn) => output.SetOn(isOn: !isOn));
    }

    public static ISwitchable Distinct(this ISwitchable target, bool initialState)
    {
        return new DistinctImpl(target, initialState);
    }

    public static ISwitchable Combine<T>(ImmutableArray<T> targets, Action<T, bool> setOn) where T : class
    {
        targets.ThrowIfDefault(nameof(targets));

        return Of(
            target: (targets, setOn),
            setOn: static (group, isOn) =>
            {
                foreach (var target in group.targets)
                {
                    group.setOn(target, isOn);
                }
            }
        );
    }

    public static ISwitchable Combine<T>(ImmutableArray<T> targets) where T : class, ISwitchable
    {
        return Combine<T>(targets, setOn: SetOn);
    }
    #endregion
}
