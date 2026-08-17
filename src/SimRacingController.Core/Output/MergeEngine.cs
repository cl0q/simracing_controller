using SimRacingController.Core.Model;

namespace SimRacingController.Core.Output;

/// <summary>
/// Combines the physical Xbox pad state with pedal outputs into the final
/// virtual pad state. Pedals replace the corresponding outputs; everything
/// else is forwarded from the physical pad.
/// </summary>
public static class MergeEngine
{
    public static PadState Merge(PadState pad, PedalOutputs pedals, PedalOutputMode mode)
    {
        PadState result = pad;

        switch (mode)
        {
            case PedalOutputMode.Triggers:
                result.RightTrigger = (float)Math.Clamp(pedals.Throttle, 0.0, 1.0);
                result.LeftTrigger = (float)Math.Clamp(pedals.Brake, 0.0, 1.0);
                break;

            case PedalOutputMode.Sticks:
                // Sims that assign axes per-function (Assetto Corsa) get 16-bit
                // resolution this way. Steering stays on the stick X axes.
                result.RightStickY = (float)Math.Clamp(pedals.Throttle, 0.0, 1.0);
                result.LeftStickY = (float)Math.Clamp(pedals.Brake, 0.0, 1.0);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
        }

        return result;
    }
}
