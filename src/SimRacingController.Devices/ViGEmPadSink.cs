using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Output;

namespace SimRacingController.Devices;

/// <summary>
/// Emits the merged state as a virtual Xbox 360 controller through the ViGEmBus
/// driver. Games see it as a normal Xbox pad.
/// </summary>
public sealed class ViGEmPadSink : IGamepadSink
{
    private readonly ViGEmClient _client;
    private readonly IXbox360Controller _pad;
    private bool _disposed;

    public string Description => "Virtual Xbox 360 Controller (ViGEm)";

    public ViGEmPadSink()
    {
        _client = new ViGEmClient();
        _pad = _client.CreateXbox360Controller();
        _pad.AutoSubmitReport = false;
        _pad.Connect();
    }

    public void Send(PadState state)
    {
        if (_disposed)
        {
            return;
        }

        state = state.Clamped();

        _pad.ResetReport();
        _pad.SetButtonsFull((ushort)state.Buttons);
        _pad.SetAxisValue(Xbox360Axis.LeftThumbX, ToInt16(state.LeftStickX));
        _pad.SetAxisValue(Xbox360Axis.LeftThumbY, ToInt16(state.LeftStickY));
        _pad.SetAxisValue(Xbox360Axis.RightThumbX, ToInt16(state.RightStickX));
        _pad.SetAxisValue(Xbox360Axis.RightThumbY, ToInt16(state.RightStickY));
        _pad.SetSliderValue(Xbox360Slider.LeftTrigger, ToByte(state.LeftTrigger));
        _pad.SetSliderValue(Xbox360Slider.RightTrigger, ToByte(state.RightTrigger));
        _pad.SubmitReport();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            Send(PadState.Neutral);
        }
        catch
        {
            // Already detached.
        }

        try
        {
            _pad.Disconnect();
        }
        catch
        {
            // Best effort.
        }

        (_pad as IDisposable)?.Dispose();
        _client.Dispose();
    }

    private static short ToInt16(float value) => (short)Math.Clamp(value * 32767f, -32768f, 32767f);

    private static byte ToByte(float value) => (byte)Math.Clamp(value * 255f, 0f, 255f);
}
