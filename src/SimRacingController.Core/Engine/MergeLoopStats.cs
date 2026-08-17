using SimRacingController.Core.Output;

namespace SimRacingController.Core.Engine;

/// <summary>
/// Immutable snapshot of the merge loop state, safe to read from any thread.
/// </summary>
public sealed record MergeLoopStats(
    double RateHz,
    PedalOutputs Pedals,
    PadState Output,
    string? LastError,
    DateTime LastErrorUtc);
