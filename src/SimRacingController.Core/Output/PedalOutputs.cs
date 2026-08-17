namespace SimRacingController.Core.Output;

/// <summary>
/// Processed pedal positions, each 0..1 (released..fully pressed).
/// </summary>
public readonly struct PedalOutputs
{
    public PedalOutputs(double throttle, double brake, double clutch)
    {
        Throttle = throttle;
        Brake = brake;
        Clutch = clutch;
    }

    public double Throttle { get; }
    public double Brake { get; }
    public double Clutch { get; }

    public static PedalOutputs Neutral => new(0, 0, 0);
}
