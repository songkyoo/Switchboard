using System.Runtime.InteropServices;

namespace Macaron.Switchboard;

internal static class OperationStateExtensions
{
    #region Types
    internal readonly ref struct Scope
    {
        #region Fields
        private readonly Span<OperationState> _state;
        #endregion

        #region Constructors
        internal Scope(ref OperationState state)
        {
            // Dispose에서 호출자의 상태를 갱신할 수 있도록 원래 필드에 대한 참조를 보관한다.
            _state = MemoryMarshal.CreateSpan(reference: ref state, length: 1);
        }
        #endregion

        #region Methods
        public void Dispose()
        {
            // 콜백에서 예외가 전파되어 Faulted가 된 인스턴스는 다시 사용할 수 없다.
            if (_state[0] == OperationState.Updating)
            {
                _state[0] = OperationState.Idle;
            }
        }
        #endregion
    }
    #endregion

    #region Static
    internal static void CheckRead(this OperationState state)
    {
        if (state == OperationState.Faulted)
        {
            throw new InvalidOperationException("This instance is faulted and cannot be reused.");
        }
    }

    internal static Scope Enter(this ref OperationState state)
    {
        state.CheckRead();

        if (state == OperationState.Updating)
        {
            throw new InvalidOperationException("An update is already in progress.");
        }

        state = OperationState.Updating;

        return new Scope(ref state);
    }

    internal static void Fail(this ref OperationState state)
    {
        state = OperationState.Faulted;
    }
    #endregion
}
