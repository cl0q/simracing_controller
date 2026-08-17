using SimRacingController.Core.Output;

namespace SimRacingController.Core.Abstractions;

/// <summary>
/// Emits the merged state as a virtual controller the games can see.
/// </summary>
public interface IGamepadSink : IDisposable
{
    string Description { get; }

    void Send(PadState state);
}
