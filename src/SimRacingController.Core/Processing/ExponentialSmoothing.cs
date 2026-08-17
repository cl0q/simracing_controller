namespace SimRacingController.Core.Processing;

/// <summary>
/// Discrete exponential moving average. Filters pedal jitter while keeping latency
/// bounded by the time constant.
/// </summary>
public sealed class ExponentialSmoothing
{
    private double? _value;

    /// <summary>Time constant in milliseconds. Values &lt;= 0 disable smoothing.</summary>
    public double TimeConstantMs { get; set; }

    public double? Current => _value;

    public void Reset() => _value = null;

    public double Next(double sample, double dtMs)
    {
        if (TimeConstantMs <= 0 || dtMs <= 0 || _value is null)
        {
            _value = sample;
            return sample;
        }

        double alpha = dtMs / (TimeConstantMs + dtMs);
        _value += alpha * (sample - _value.Value);
        return _value.Value;
    }
}
