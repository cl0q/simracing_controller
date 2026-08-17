namespace SimRacingController.Core.Model;

/// <summary>
/// Calibration and response settings for one physical pedal axis.
/// </summary>
public sealed class PedalAxisConfig
{
    /// <summary>
    /// Index into the axis array reported by the pedal source
    /// (0=X, 1=Y, 2=Z, 3=Rx, 4=Ry, 5=Rz, 6=Slider0, 7=Slider1). Null = unassigned.
    /// </summary>
    public int? AxisIndex { get; set; }

    public bool Invert { get; set; }

    /// <summary>Raw value when the pedal is fully released.</summary>
    public int RawMin { get; set; }

    /// <summary>Raw value when the pedal is fully pressed.</summary>
    public int RawMax { get; set; } = 65535;

    /// <summary>Normalized deadzone at the released end (0..0.5).</summary>
    public double Deadzone { get; set; } = 0.01;

    /// <summary>
    /// Response curve exponent applied after deadzone.
    /// 1.0 = linear, &gt;1 = progressive (good for load cell brakes), &lt;1 = aggressive bite.
    /// </summary>
    public double CurveExponent { get; set; } = 1.0;

    /// <summary>Exponential smoothing time constant in milliseconds. 0 = off.</summary>
    public double SmoothingMs { get; set; } = 30;

    public PedalAxisConfig Clone() => (PedalAxisConfig)MemberwiseClone();

    /// <summary>Clamps every field into its valid range (guards hand-edited JSON).</summary>
    public void Sanitize()
    {
        if (AxisIndex is < 0 or > 7)
        {
            AxisIndex = null;
        }

        Deadzone = Math.Clamp(Deadzone, 0.0, 0.5);
        CurveExponent = Math.Clamp(CurveExponent, 0.1, 5.0);
        SmoothingMs = Math.Clamp(SmoothingMs, 0.0, 500.0);
    }
}
