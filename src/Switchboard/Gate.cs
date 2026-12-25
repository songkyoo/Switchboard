namespace Macaron.Switchboard;

public static class Gate
{
    #region Types
    public readonly struct Unspecified;

    public readonly struct Specified;
    #endregion

    #region Constants
    internal const int UsePortCount = -1;
    #endregion

    #region Static
    public static GateFactory<Unspecified> All(ISwitchable target)
    {
        return new GateFactory<Unspecified>(
            target,
            minimum: UsePortCount,
            maximum: UsePortCount,
            initialState: false
        );
    }

    public static GateFactory<Specified> All(ISwitchable target, bool initialState)
    {
        return new GateFactory<Specified>(
            target,
            minimum: UsePortCount,
            maximum: UsePortCount,
            initialState
        );
    }

    public static GateFactory<Unspecified> Any(ISwitchable target)
    {
        return new GateFactory<Unspecified>(
            target,
            minimum: 1,
            maximum: UsePortCount,
            initialState: false
        );
    }

    public static GateFactory<Specified> Any(ISwitchable target, bool initialState)
    {
        return new GateFactory<Specified>(
            target,
            minimum: 1,
            maximum: UsePortCount,
            initialState
        );
    }

    public static GateFactory<Unspecified> None(ISwitchable target)
    {
        return new GateFactory<Unspecified>(
            target,
            minimum: 0,
            maximum: 0,
            initialState: false
        );
    }

    public static GateFactory<Specified> None(ISwitchable target, bool initialState)
    {
        return new GateFactory<Specified>(
            target,
            minimum: 0,
            maximum: 0,
            initialState
        );
    }

    public static GateFactory<Unspecified> Exactly(ISwitchable target, int count)
    {
        ValidateBound(value: count, paramName: nameof(count));

        return new GateFactory<Unspecified>(
            target,
            minimum: count,
            maximum: count,
            initialState: false
        );
    }

    public static GateFactory<Specified> Exactly(ISwitchable target, int count, bool initialState)
    {
        ValidateBound(value: count, paramName: nameof(count));

        return new GateFactory<Specified>(
            target,
            minimum: count,
            maximum: count,
            initialState
        );
    }

    public static GateFactory<Unspecified> AtLeast(ISwitchable target, int minimum)
    {
        ValidateBound(value: minimum, paramName: nameof(minimum));

        return new GateFactory<Unspecified>(
            target,
            minimum,
            maximum: UsePortCount,
            initialState: false
        );
    }

    public static GateFactory<Specified> AtLeast(ISwitchable target, int minimum, bool initialState)
    {
        ValidateBound(value: minimum, paramName: nameof(minimum));

        return new GateFactory<Specified>(
            target,
            minimum,
            maximum: UsePortCount,
            initialState
        );
    }

    public static GateFactory<Unspecified> AtMost(ISwitchable target, int maximum)
    {
        ValidateBound(value: maximum, paramName: nameof(maximum));

        return new GateFactory<Unspecified>(
            target,
            minimum: 0,
            maximum,
            initialState: false
        );
    }

    public static GateFactory<Specified> AtMost(ISwitchable target, int maximum, bool initialState)
    {
        ValidateBound(value: maximum, paramName: nameof(maximum));

        return new GateFactory<Specified>(
            target,
            minimum: 0,
            maximum,
            initialState
        );
    }

    public static GateFactory<Unspecified> Between(ISwitchable target, int minimum, int maximum)
    {
        ValidateRange(minimum, maximum);

        return new GateFactory<Unspecified>(
            target,
            minimum,
            maximum,
            initialState: false
        );
    }

    public static GateFactory<Specified> Between(
        ISwitchable target,
        int minimum,
        int maximum,
        bool initialState
    )
    {
        ValidateRange(minimum, maximum);

        return new GateFactory<Specified>(
            target,
            minimum,
            maximum,
            initialState
        );
    }

    private static void ValidateBound(int value, string paramName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(paramName);
        }
    }

    private static void ValidateRange(int minimum, int maximum)
    {
        ValidateBound(value: minimum, paramName: nameof(minimum));
        ValidateBound(value: maximum, paramName: nameof(maximum));

        if (minimum > maximum)
        {
            throw new ArgumentException(
                message: "The maximum must be at least the minimum.",
                paramName: nameof(maximum)
            );
        }
    }
    #endregion
}
