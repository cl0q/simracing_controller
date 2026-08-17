using SimRacingController.Core.Output;

namespace SimRacingController.Core.Abstractions;

/// <summary>
/// Reads the physical Xbox controller state.
/// </summary>
public interface IGamepadSource : IDisposable
{
    string Description { get; }

    bool TryRead(out PadState state);
}
