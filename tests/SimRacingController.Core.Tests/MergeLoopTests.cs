using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Engine;
using SimRacingController.Core.Model;
using SimRacingController.Core.Output;
using Xunit;

namespace SimRacingController.Core.Tests;

public class MergeLoopTests
{
    private sealed class FakePedalSource : IPedalAxisSource
    {
        public int[] Axes { get; set; } = new int[8];
        public bool Fail { get; set; }
        public string Description => "fake pedals";

        public bool TryReadAxes(out int[] axes)
        {
            axes = Axes;
            return !Fail;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakePadSource : IGamepadSource
    {
        public PadState State { get; set; } = PadState.Neutral;
        public string Description => "fake pad";

        public bool TryRead(out PadState state)
        {
            state = State;
            return true;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeSink : IGamepadSink
    {
        public PadState Last { get; private set; }
        public int Count { get; private set; }
        public string Description => "fake sink";

        public void Send(PadState state)
        {
            Last = state;
            Count++;
        }

        public void Dispose()
        {
        }
    }

    private static Profile CreateTestProfile() => new()
    {
        PollIntervalMs = 2,
        OutputMode = PedalOutputMode.Triggers,
        Throttle = new PedalAxisConfig
        {
            AxisIndex = 0,
            RawMin = 0,
            RawMax = 60000,
            Deadzone = 0,
            CurveExponent = 1.0,
            SmoothingMs = 0,
        },
        Brake = new PedalAxisConfig
        {
            AxisIndex = 2,
            RawMin = 0,
            RawMax = 60000,
            Deadzone = 0,
            CurveExponent = 1.0,
            SmoothingMs = 0,
        },
        Clutch = new PedalAxisConfig { AxisIndex = null },
    };

    [Fact]
    public void Loop_MergesPedalsAndPad()
    {
        var pedals = new FakePedalSource
        {
            Axes = new[] { 30000, 0, 15000, 0, 0, 0, 0, 0 },
        };
        var pad = new FakePadSource
        {
            State = new PadState { LeftStickX = 0.4f, Buttons = GamepadButtons.A },
        };
        var sink = new FakeSink();

        using var loop = new MergeLoop(pedals, pad, sink, CreateTestProfile());
        loop.Start();
        Assert.True(SpinWait.SpinUntil(() => sink.Count > 10, TimeSpan.FromSeconds(2)), "loop should produce states");
        PadState last = sink.Last;
        double rateHz = loop.Stats.RateHz;
        loop.Stop();

        // 30000/60000 throttle on RT, 15000/60000 brake on LT, pad forwarded.
        Assert.Equal(0.5f, last.RightTrigger, 2);
        Assert.Equal(0.25f, last.LeftTrigger, 2);
        Assert.Equal(0.4f, last.LeftStickX, 2);
        Assert.Equal(GamepadButtons.A, last.Buttons);
        Assert.True(rateHz > 10, $"rate was {rateHz}");
    }

    [Fact]
    public void Loop_HoldsLastPedals_OnTransientReadFailure()
    {
        var pedals = new FakePedalSource
        {
            Axes = new[] { 60000, 0, 0, 0, 0, 0, 0, 0 },
        };
        var sink = new FakeSink();

        using var loop = new MergeLoop(pedals, null, sink, CreateTestProfile());
        loop.Start();
        Assert.True(SpinWait.SpinUntil(() => sink.Last.RightTrigger > 0.9f, TimeSpan.FromSeconds(2)));

        pedals.Fail = true;
        Thread.Sleep(100);

        Assert.Equal(1.0f, sink.Last.RightTrigger, 2);
        loop.Stop();
    }

    [Fact]
    public void Loop_WithoutSources_SendsNeutral()
    {
        var sink = new FakeSink();
        using var loop = new MergeLoop(null, null, sink, CreateTestProfile());
        loop.Start();
        Assert.True(SpinWait.SpinUntil(() => sink.Count > 5, TimeSpan.FromSeconds(2)));
        loop.Stop();

        Assert.Equal(PadState.Neutral, sink.Last);
    }

    [Fact]
    public void Stop_SendsNeutralState()
    {
        var pedals = new FakePedalSource
        {
            Axes = new[] { 60000, 0, 60000, 0, 0, 0, 0, 0 },
        };
        var sink = new FakeSink();

        var loop = new MergeLoop(pedals, null, sink, CreateTestProfile());
        loop.Start();
        Assert.True(SpinWait.SpinUntil(() => sink.Last.RightTrigger > 0.9f, TimeSpan.FromSeconds(2)));

        loop.Stop();
        Assert.Equal(PadState.Neutral, sink.Last);
        Assert.False(loop.IsRunning);
    }

    [Fact]
    public void UpdateProfile_ChangesMappingLive()
    {
        var pedals = new FakePedalSource
        {
            Axes = new[] { 60000, 0, 0, 0, 0, 0, 0, 0 },
        };
        var sink = new FakeSink();

        using var loop = new MergeLoop(pedals, null, sink, CreateTestProfile());
        loop.Start();
        Assert.True(SpinWait.SpinUntil(() => sink.Last.RightTrigger > 0.9f, TimeSpan.FromSeconds(2)));

        Profile sticksProfile = CreateTestProfile();
        sticksProfile.OutputMode = PedalOutputMode.Sticks;
        loop.UpdateProfile(sticksProfile);

        Assert.True(SpinWait.SpinUntil(() => sink.Last.RightStickY > 0.9f, TimeSpan.FromSeconds(2)));
        Assert.Equal(0f, sink.Last.RightTrigger, 2);
        loop.Stop();
    }
}
