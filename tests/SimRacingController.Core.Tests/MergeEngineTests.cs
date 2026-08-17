using SimRacingController.Core.Model;
using SimRacingController.Core.Output;
using Xunit;

namespace SimRacingController.Core.Tests;

public class MergeEngineTests
{
    private static PadState SamplePad() => new()
    {
        LeftStickX = 0.5f,
        LeftStickY = -0.25f,
        RightStickX = -0.75f,
        RightStickY = 0.1f,
        LeftTrigger = 0.9f,
        RightTrigger = 0.8f,
        Buttons = GamepadButtons.A | GamepadButtons.LeftShoulder,
    };

    [Fact]
    public void TriggersMode_ReplacesTriggersAndKeepsEverythingElse()
    {
        var pedals = new PedalOutputs(throttle: 1.0, brake: 0.25, clutch: 0.5);

        PadState result = MergeEngine.Merge(SamplePad(), pedals, PedalOutputMode.Triggers);

        Assert.Equal(1.0f, result.RightTrigger, 5);
        Assert.Equal(0.25f, result.LeftTrigger, 5);
        Assert.Equal(0.5f, result.LeftStickX, 5);
        Assert.Equal(-0.25f, result.LeftStickY, 5);
        Assert.Equal(-0.75f, result.RightStickX, 5);
        Assert.Equal(0.1f, result.RightStickY, 5);
        Assert.Equal(GamepadButtons.A | GamepadButtons.LeftShoulder, result.Buttons);
    }

    [Fact]
    public void SticksMode_WritesPedalsToStickYAxes()
    {
        var pedals = new PedalOutputs(throttle: 0.7, brake: 0.3, clutch: 0);

        PadState result = MergeEngine.Merge(SamplePad(), pedals, PedalOutputMode.Sticks);

        Assert.Equal(0.7f, result.RightStickY, 5);
        Assert.Equal(0.3f, result.LeftStickY, 5);
        // Steering axis and triggers are forwarded untouched.
        Assert.Equal(0.5f, result.LeftStickX, 5);
        Assert.Equal(0.9f, result.LeftTrigger, 5);
        Assert.Equal(0.8f, result.RightTrigger, 5);
    }

    [Fact]
    public void PedalValues_AreClamped()
    {
        var pedals = new PedalOutputs(throttle: 1.5, brake: -0.5, clutch: 0);

        PadState triggers = MergeEngine.Merge(PadState.Neutral, pedals, PedalOutputMode.Triggers);
        Assert.Equal(1.0f, triggers.RightTrigger, 5);
        Assert.Equal(0.0f, triggers.LeftTrigger, 5);

        PadState sticks = MergeEngine.Merge(PadState.Neutral, pedals, PedalOutputMode.Sticks);
        Assert.Equal(1.0f, sticks.RightStickY, 5);
        Assert.Equal(0.0f, sticks.LeftStickY, 5);
    }

    [Fact]
    public void NeutralPadAndPedals_ProduceNeutralState()
    {
        PadState result = MergeEngine.Merge(PadState.Neutral, PedalOutputs.Neutral, PedalOutputMode.Triggers);
        Assert.Equal(PadState.Neutral, result);
    }
}
