namespace Macaron.Switchboard;

public interface ISwitchSignal : ISwitchState
{
    event Action<bool> Changed;
}
