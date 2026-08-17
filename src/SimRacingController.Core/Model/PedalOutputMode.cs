namespace SimRacingController.Core.Model;

/// <summary>
/// Where pedal outputs are written on the virtual gamepad.
/// Triggers: works everywhere (8-bit resolution, games expect it).
/// Sticks: 16-bit resolution for sims that let you assign axes freely (e.g. Assetto Corsa).
/// </summary>
public enum PedalOutputMode
{
    Triggers,
    Sticks,
}
