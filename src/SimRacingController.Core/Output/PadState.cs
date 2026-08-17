namespace SimRacingController.Core.Output;

/// <summary>
/// Complete state of an Xbox-style gamepad. Sticks are -1..1, triggers are 0..1.
/// </summary>
public struct PadState
{
    public float LeftStickX;
    public float LeftStickY;
    public float RightStickX;
    public float RightStickY;
    public float LeftTrigger;
    public float RightTrigger;
    public GamepadButtons Buttons;

    public static PadState Neutral => default;

    public readonly PadState Clamped() => new()
    {
        LeftStickX = Math.Clamp(LeftStickX, -1f, 1f),
        LeftStickY = Math.Clamp(LeftStickY, -1f, 1f),
        RightStickX = Math.Clamp(RightStickX, -1f, 1f),
        RightStickY = Math.Clamp(RightStickY, -1f, 1f),
        LeftTrigger = Math.Clamp(LeftTrigger, 0f, 1f),
        RightTrigger = Math.Clamp(RightTrigger, 0f, 1f),
        Buttons = Buttons,
    };
}
