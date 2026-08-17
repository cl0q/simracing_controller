using SimRacingController.Core.Abstractions;
using Vortice.DirectInput;

namespace SimRacingController.Devices;

/// <summary>
/// Reads the pedal set through DirectInput. The CSL Elite pedals enumerate as a
/// joystick-class HID device; the physical axis a pedal lives on differs per
/// device, so calibration maps them (see PedalAxisConfig.AxisIndex).
/// Axis order: 0=X, 1=Y, 2=Z, 3=Rx, 4=Ry, 5=Rz, 6=Slider0, 7=Slider1.
/// </summary>
public sealed class DirectInputPedalSource : IPedalAxisSource
{
    public const int AxisCount = 8;

    private readonly object _gate = new();
    private readonly IDirectInput8 _directInput;
    private readonly IDirectInputDevice8 _device;
    private JoystickState _state = new();
    private bool _disposed;

    public string Description { get; }

    private DirectInputPedalSource(IDirectInput8 directInput, IDirectInputDevice8 device, string name)
    {
        _directInput = directInput;
        _device = device;
        Description = name;
    }

    public static IReadOnlyList<PedalDeviceInfo> EnumerateDevices()
    {
        IDirectInput8 directInput = DInput.DirectInput8Create();
        try
        {
            IList<DeviceInstance> devices = directInput.GetDevices(
                DeviceClass.GameControl,
                DeviceEnumerationFlags.AttachedOnly);

            return devices
                .Select(d => new PedalDeviceInfo(d.InstanceGuid, d.InstanceName))
                .ToList();
        }
        finally
        {
            directInput.Dispose();
        }
    }

    /// <summary>
    /// Opens a pedal device by instance GUID.
    /// </summary>
    public static DirectInputPedalSource Open(Guid instanceGuid)
    {
        IDirectInput8 directInput = DInput.DirectInput8Create();
        IDirectInputDevice8 device;
        try
        {
            device = directInput.CreateDevice(instanceGuid);
        }
        catch
        {
            directInput.Dispose();
            throw;
        }

        try
        {
            device.SetDataFormat<RawJoystickState>();
            device.Acquire();
        }
        catch
        {
            device.Dispose();
            directInput.Dispose();
            throw;
        }

        return new DirectInputPedalSource(directInput, device, GetDeviceName(directInput, instanceGuid));
    }

    /// <summary>
    /// Opens the device saved in the profile, falling back to the first
    /// pedal-looking device, then to the first game controller overall.
    /// </summary>
    public static DirectInputPedalSource? OpenAuto(Guid? preferredGuid)
    {
        IReadOnlyList<PedalDeviceInfo> devices = EnumerateDevices();
        if (devices.Count == 0)
        {
            return null;
        }

        PedalDeviceInfo? selected = null;
        if (preferredGuid is { } guid)
        {
            selected = devices.FirstOrDefault(d => d.InstanceGuid == guid);
        }

        selected ??= devices.FirstOrDefault(d => d.LooksLikePedals) ?? devices[0];

        try
        {
            return Open(selected.InstanceGuid);
        }
        catch
        {
            return null;
        }
    }

    public bool TryReadAxes(out int[] axes)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                axes = Array.Empty<int>();
                return false;
            }

            try
            {
                _device.Poll();
                _device.GetCurrentJoystickState(ref _state);

                axes = new int[AxisCount];
                axes[0] = _state.X;
                axes[1] = _state.Y;
                axes[2] = _state.Z;
                axes[3] = _state.RotationX;
                axes[4] = _state.RotationY;
                axes[5] = _state.RotationZ;
                axes[6] = _state.Sliders[0];
                axes[7] = _state.Sliders[1];
                return true;
            }
            catch
            {
                // Device likely unplugged or in a bad state; try to re-acquire on
                // the next read so a replug heals without a restart.
                TryReacquire();
                axes = Array.Empty<int>();
                return false;
            }
        }
    }

    private void TryReacquire()
    {
        try
        {
            _device.Acquire();
        }
        catch
        {
            // Still gone; keep returning false until it comes back.
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            try
            {
                _device.Unacquire();
            }
            catch
            {
                // Best effort.
            }

            _device.Dispose();
            _directInput.Dispose();
        }
    }

    private static string GetDeviceName(IDirectInput8 directInput, Guid instanceGuid)
    {
        try
        {
            DeviceInstance? info = directInput
                .GetDevices(DeviceClass.GameControl, DeviceEnumerationFlags.AllDevices)
                .FirstOrDefault(d => d.InstanceGuid == instanceGuid);
            return info?.InstanceName ?? instanceGuid.ToString();
        }
        catch
        {
            return instanceGuid.ToString();
        }
    }
}
