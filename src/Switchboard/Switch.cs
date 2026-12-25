namespace Macaron.Switchboard;

public sealed class Switch(bool initialState = false) : ISwitchable, ISwitchSignal
{
    #region Fields
    private OperationState _operation;
    private bool _isOn = initialState;
    private Action<bool>? _changed;
    #endregion

    #region ISwitchable Interface
    public void SetOn(bool isOn)
    {
        using var scope = _operation.Enter();

        if (_isOn == isOn)
        {
            return;
        }

        _isOn = isOn;

        try
        {
            _changed?.Invoke(isOn);
        }
        catch
        {
            _operation.Fail();

            throw;
        }
    }
    #endregion

    #region ISwitchSignal Interface
    public bool IsOn
    {
        get
        {
            _operation.CheckRead();

            return _isOn;
        }
    }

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
}
