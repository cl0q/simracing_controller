using System.Runtime.InteropServices;
using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Output;

namespace SimRacingController.Devices;

/// <summary>
/// Reads a physical Xbox controller through XInput. Hand-rolled P/Invoke because
/// the API surface is tiny and stable (xinput1_4.dll ships with Windows 10+).
/// </summary>
public sealed class XInputPadSource : IGamepadSource
{
    private const int ErrorSuccess = 0;
    private const int MaxPads = 4;

    // Official XInput deadzones.
    private const short LeftThumbDeadzone = 7849;
    private const short RightThumbDeadzone = 8689;
    private const byte TriggerThreshold = 30;

    private readonly int _userIndex;

    public string Description { get; }

    public XInputPadSource(int userIndex)
    {
        if (userIndex is < 0 or >= MaxPads)
        {
            throw new ArgumentOutOfRangeException(nameof(userIndex), userIndex, "Must be 0-3.");
        }

        _userIndex = userIndex;
        Description = $"Xbox controller (player {userIndex + 1})";
    }

    /// <summary>Opens the preferred pad, or the first connected one.</summary>
    public static XInputPadSource? OpenAuto(int? preferredIndex)
    {
        if (preferredIndex is { } index && IsConnected(index))
        {
            return new XInputPadSource(index);
        }

        for (int i = 0; i < MaxPads; i++)
        {
            if (IsConnected(i))
            {
                return new XInputPadSource(i);
            }
        }

        return null;
    }

    public static bool IsConnected(int userIndex)
    {
        if (userIndex is < 0 or >= MaxPads)
        {
            return false;
        }

        return XInputGetState((uint)userIndex, out _) == ErrorSuccess;
    }

    public bool TryRead(out PadState state)
    {
        if (XInputGetState((uint)_userIndex, out XInputState raw) != ErrorSuccess)
        {
            state = PadState.Neutral;
            return false;
        }

        XInputGamepad pad = raw.Gamepad;
        state = new PadState
        {
            LeftStickX = ApplyStickDeadzone(pad.LeftThumbX, pad.LeftThumbY, LeftThumbDeadzone).x,
            LeftStickY = ApplyStickDeadzone(pad.LeftThumbX, pad.LeftThumbY, LeftThumbDeadzone).y,
            RightStickX = ApplyStickDeadzone(pad.RightThumbX, pad.RightThumbY, RightThumbDeadzone).x,
            RightStickY = ApplyStickDeadzone(pad.RightThumbX, pad.RightThumbY, RightThumbDeadzone).y,
            LeftTrigger = ApplyTriggerDeadzone(pad.LeftTrigger),
            RightTrigger = ApplyTriggerDeadzone(pad.RightTrigger),
            Buttons = (GamepadButtons)pad.Buttons,
        };
        return true;
    }

    public void Dispose()
    {
    }

    internal static (float x, float y) ApplyStickDeadzone(short rawX, short rawY, int deadzone)
    {
        float magnitude = MathF.Sqrt((rawX * rawX) + (rawY * rawY));
        if (magnitude < deadzone)
        {
            return (0, 0);
        }

        float scaled = Math.Clamp((magnitude - deadzone) / (32767f - deadzone), 0f, 1f);
        float scale = scaled / magnitude;
        return (Math.Clamp(rawX * scale, -1f, 1f), Math.Clamp(rawY * scale, -1f, 1f));
    }

    internal static float ApplyTriggerDeadzone(byte raw)
    {
        if (raw <= TriggerThreshold)
        {
            return 0;
        }

        return Math.Clamp((raw - TriggerThreshold) / (255f - TriggerThreshold), 0f, 1f);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short LeftThumbX;
        public short LeftThumbY;
        public short RightThumbX;
        public short RightThumbY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern int XInputGetState(uint dwUserIndex, out XInputState pState);
}
