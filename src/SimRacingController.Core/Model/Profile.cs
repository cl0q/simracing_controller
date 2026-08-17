namespace SimRacingController.Core.Model;

/// <summary>
/// A saved configuration: which devices to use, how each pedal is calibrated,
/// and where pedal outputs land on the virtual gamepad.
/// </summary>
public sealed class Profile
{
    public string Name { get; set; } = "Default";

    /// <summary>DirectInput instance GUID of the pedal device, or null to auto-pick.</summary>
    public string? PedalDeviceGuid { get; set; }

    /// <summary>Human readable device name at the time the profile was saved (display only).</summary>
    public string? PedalDeviceName { get; set; }

    /// <summary>XInput user index of the physical Xbox pad (0-3), or null to auto-pick.</summary>
    public int? XboxPadIndex { get; set; }

    public PedalOutputMode OutputMode { get; set; } = PedalOutputMode.Triggers;

    /// <summary>Main loop period in milliseconds (8 ms ~ 125 Hz).</summary>
    public int PollIntervalMs { get; set; } = 8;

    public PedalAxisConfig Throttle { get; set; } = new()
    {
        Deadzone = 0.01,
        CurveExponent = 1.0,
        SmoothingMs = 20,
    };

    public PedalAxisConfig Brake { get; set; } = new()
    {
        Deadzone = 0.01,
        // Load cell brake: progressive curve makes modulation easier.
        CurveExponent = 1.6,
        SmoothingMs = 30,
    };

    public PedalAxisConfig Clutch { get; set; } = new()
    {
        Deadzone = 0.02,
        CurveExponent = 1.0,
        SmoothingMs = 20,
    };

    public PedalAxisConfig For(PedalRole role) => role switch
    {
        PedalRole.Throttle => Throttle,
        PedalRole.Brake => Brake,
        PedalRole.Clutch => Clutch,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };

    /// <summary>Clamps every field into its valid range (guards hand-edited JSON).</summary>
    public void Sanitize()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = "Default";
        }

        PollIntervalMs = Math.Clamp(PollIntervalMs, 1, 50);

        if (XboxPadIndex is < 0 or > 3)
        {
            XboxPadIndex = null;
        }

        Throttle.Sanitize();
        Brake.Sanitize();
        Clutch.Sanitize();
    }
}
