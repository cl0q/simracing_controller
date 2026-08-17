namespace SimRacingController.Core.Processing;

/// <summary>
/// Power response curve used for pedal feel tuning.
/// </summary>
public static class ResponseCurve
{
    public const double MinExponent = 0.1;
    public const double MaxExponent = 5.0;

    public static double Apply(double input, double exponent)
    {
        input = Math.Clamp(input, 0.0, 1.0);
        exponent = Math.Clamp(exponent, MinExponent, MaxExponent);
        return Math.Pow(input, exponent);
    }
}
