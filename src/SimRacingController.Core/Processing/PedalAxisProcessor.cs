using SimRacingController.Core.Model;

namespace SimRacingController.Core.Processing;

/// <summary>
/// Turns one raw pedal axis value into a clean 0..1 output:
/// normalize (calibrated min/max, invert) -> deadzone -> response curve -> smoothing.
/// </summary>
public sealed class PedalAxisProcessor
{
    private readonly ExponentialSmoothing _smoothing = new();

    public PedalAxisProcessor(PedalAxisConfig config)
    {
        Config = config;
    }

    public PedalAxisConfig Config { get; private set; }

    public double LastOutput { get; private set; }

    public void SetConfig(PedalAxisConfig config)
    {
        Config = config;
        _smoothing.Reset();
    }

    public double Process(int raw, double dtMs)
    {
        double value = Normalize(raw);
        value = ApplyDeadzone(value, Config.Deadzone);
        value = ResponseCurve.Apply(value, Config.CurveExponent);

        _smoothing.TimeConstantMs = Config.SmoothingMs;
        value = _smoothing.Next(value, dtMs);

        LastOutput = value;
        return value;
    }

    public void Reset()
    {
        _smoothing.Reset();
        LastOutput = 0;
    }

    public double Normalize(int raw)
    {
        int min = Math.Min(Config.RawMin, Config.RawMax);
        int max = Math.Max(Config.RawMin, Config.RawMax);
        if (max == min)
        {
            return 0;
        }

        double normalized = (raw - min) / (double)(max - min);
        normalized = Math.Clamp(normalized, 0.0, 1.0);

        return Config.Invert ? 1.0 - normalized : normalized;
    }

    public static double ApplyDeadzone(double value, double deadzone)
    {
        deadzone = Math.Clamp(deadzone, 0.0, 0.99);
        if (value <= deadzone)
        {
            return 0;
        }

        return (value - deadzone) / (1.0 - deadzone);
    }
}
