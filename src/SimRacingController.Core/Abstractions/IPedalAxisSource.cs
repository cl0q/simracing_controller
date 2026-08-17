namespace SimRacingController.Core.Abstractions;

/// <summary>
/// Reads raw axis values from the pedal device.
/// Axis order: 0=X, 1=Y, 2=Z, 3=Rx, 4=Ry, 5=Rz, 6=Slider0, 7=Slider1.
/// </summary>
public interface IPedalAxisSource : IDisposable
{
    string Description { get; }

    /// <summary>
    /// Reads the current raw axis values. Returns false when the device
    /// cannot be read; callers should keep the last known values briefly
    /// and surface the error.
    /// </summary>
    bool TryReadAxes(out int[] axes);
}
