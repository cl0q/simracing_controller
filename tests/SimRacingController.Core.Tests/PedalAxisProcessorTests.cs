using SimRacingController.Core.Model;
using SimRacingController.Core.Processing;
using Xunit;

namespace SimRacingController.Core.Tests;

public class PedalAxisProcessorTests
{
    private static PedalAxisProcessor CreateProcessor(
        int rawMin = 0,
        int rawMax = 65535,
        bool invert = false,
        double deadzone = 0,
        double exponent = 1.0,
        double smoothingMs = 0)
    {
        return new PedalAxisProcessor(new PedalAxisConfig
        {
            AxisIndex = 0,
            RawMin = rawMin,
            RawMax = rawMax,
            Invert = invert,
            Deadzone = deadzone,
            CurveExponent = exponent,
            SmoothingMs = smoothingMs,
        });
    }

    [Fact]
    public void Normalizes_MidRange()
    {
        var processor = CreateProcessor(rawMin: 1000, rawMax: 2000);
        Assert.Equal(0.5, processor.Process(1500, 8), 10);
    }

    [Fact]
    public void Invert_FlipsRange()
    {
        var processor = CreateProcessor(rawMin: 1000, rawMax: 2000, invert: true);
        Assert.Equal(1.0, processor.Process(1000, 8), 10);
        Assert.Equal(0.0, processor.Process(2000, 8), 10);
    }

    [Fact]
    public void OutOfRange_IsClamped()
    {
        var processor = CreateProcessor(rawMin: 1000, rawMax: 2000);
        Assert.Equal(0.0, processor.Process(500, 8), 10);
        Assert.Equal(1.0, processor.Process(3000, 8), 10);
    }

    [Fact]
    public void ZeroRange_ReturnsZero()
    {
        var processor = CreateProcessor(rawMin: 1000, rawMax: 1000);
        Assert.Equal(0.0, processor.Process(1000, 8), 10);
    }

    [Fact]
    public void Deadzone_SuppressesLowValues()
    {
        var processor = CreateProcessor(deadzone: 0.1);
        int raw = (int)(0.05 * 65535);
        Assert.Equal(0.0, processor.Process(raw, 8), 10);
    }

    [Fact]
    public void Deadzone_RescalesAboveThreshold()
    {
        var processor = CreateProcessor(deadzone: 0.1);
        int raw = (int)(0.55 * 65535);
        Assert.Equal(0.5, processor.Process(raw, 8), 2);
        Assert.Equal(1.0, processor.Process(65535, 8), 2);
    }

    [Fact]
    public void Curve_IsAppliedAfterDeadzone()
    {
        var processor = CreateProcessor(deadzone: 0.1, exponent: 2.0);
        int raw = (int)(0.55 * 65535); // 0.5 after deadzone -> 0.25 after curve
        Assert.Equal(0.25, processor.Process(raw, 8), 2);
    }

    [Fact]
    public void Smoothing_SlowsSteps()
    {
        var processor = CreateProcessor(smoothingMs: 10);
        processor.Process(65535, 8);          // prime at 1.0
        double value = processor.Process(0, 10); // dt == tau -> half way down
        Assert.Equal(0.5, value, 10);
    }

    [Fact]
    public void SetConfig_ResetsSmoothingState()
    {
        var processor = CreateProcessor(smoothingMs: 10);
        processor.Process(65535, 8);
        processor.SetConfig(new PedalAxisConfig
        {
            AxisIndex = 0,
            RawMin = 0,
            RawMax = 65535,
            SmoothingMs = 0,
        });
        Assert.Equal(0.0, processor.Process(0, 8), 10);
    }

    [Theory]
    [InlineData(0.3, 0.0, 0.3)]
    [InlineData(0.05, 0.1, 0.0)]
    [InlineData(0.55, 0.1, 0.5)]
    [InlineData(1.0, 0.1, 1.0)]
    public void ApplyDeadzone_RescalesCorrectly(double value, double deadzone, double expected)
    {
        Assert.Equal(expected, PedalAxisProcessor.ApplyDeadzone(value, deadzone), 10);
    }
}
