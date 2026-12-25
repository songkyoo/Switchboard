namespace Macaron.Switchboard;

public sealed class Latch : ISwitchSignal
{
    #region Types
    private sealed class Handle : IDisposable
    {
        #region Fields
        private Latch? _owner;
        #endregion

        #region Constructors
        internal Handle(Latch owner)
        {
            _owner = owner;
        }
        #endregion

        #region IDisposable Interface
        public void Dispose()
        {
            var owner = _owner;

            // 해제 중 콜백이 같은 핸들을 다시 Dispose해도 한 번만 해제한다.
            _owner = null;

            owner?.Release();
        }
        #endregion
    }
    #endregion

    #region Fields
    private readonly ISwitchable _target;
    private OperationState _operation;
    private int _count;
    private Action<bool>? _changed;
    #endregion

    #region Properties
    public int Count
    {
        get
        {
            _operation.CheckRead();

            return _count;
        }
    }
    #endregion

    #region Constructors
    public Latch(ISwitchable target)
    {
        _target = target;
        _target.SetOn(isOn: false);
    }
    #endregion

    #region ISwitchSignal Interface
    public bool IsOn => Count > 0;

    public event Action<bool> Changed
    {
        add
        {
            _operation.CheckRead();
            _changed += value;
        }
        remove => _changed -= value;
    }
    #endregion

    #region Methods
    public IDisposable Acquire()
    {
        using var scope = _operation.Enter();
        var nextCount = checked(_count + 1);
        var handle = new Handle(owner: this);

        _count = nextCount;

        if (_count == 1)
        {
            Apply(isOn: true);
        }

        return handle;
    }

    private void Apply(bool isOn)
    {
        try
        {
            _target.SetOn(isOn);
            _changed?.Invoke(isOn);
        }
        catch
        {
            _operation.Fail();

            throw;
        }
    }

    private void Release()
    {
        using var scope = _operation.Enter();

        if (_count <= 0)
        {
            _operation.Fail();

            throw new InvalidOperationException("No acquisition is outstanding.");
        }

        _count -= 1;

        if (_count == 0)
        {
            Apply(isOn: false);
        }
    }
    #endregion
}
