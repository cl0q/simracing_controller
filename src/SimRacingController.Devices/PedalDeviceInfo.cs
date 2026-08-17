namespace SimRacingController.Devices;

/// <summary>
/// A DirectInput game controller candidate for the pedal set.
/// </summary>
public sealed record PedalDeviceInfo(Guid InstanceGuid, string Name)
{
    /// <summary>
    /// Heuristic for pre-selecting the Fanatec pedal device in the UI.
    /// </summary>
    public bool LooksLikePedals
    {
        get
        {
            string lower = Name.ToLowerInvariant();
            return lower.Contains("fanatec") || lower.Contains("pedal") || lower.Contains("cs ");
        }
    }
}
