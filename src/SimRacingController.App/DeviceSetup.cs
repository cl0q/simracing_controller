using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Model;
using SimRacingController.Devices;

namespace SimRacingController.App;

/// <summary>
/// Builds device sources/sinks from a profile.
/// </summary>
internal static class DeviceSetup
{
    public static Guid? ParseGuid(string? value)
        => Guid.TryParse(value, out Guid guid) ? guid : null;

    public static DirectInputPedalSource? CreatePedalSource(Profile profile)
        => DirectInputPedalSource.OpenAuto(ParseGuid(profile.PedalDeviceGuid));

    public static IGamepadSource? CreatePadSource(Profile profile)
        => XInputPadSource.OpenAuto(profile.XboxPadIndex);

    public static IGamepadSink CreateSink()
        => new ViGEmPadSink();
}
