using SimRacingController.Core.Processing;
using Xunit;

namespace SimRacingController.Core.Tests;

public class ResponseCurveTests
{
    [Fact]
    public void LinearExponent_IsIdentity()
    {
        Assert.Equal(0.25, ResponseCurve.Apply(0.25, 1.0), 10);
        Assert.Equal(0.75, ResponseCurve.Apply(0.75, 1.0), 10);
    }

    [Fact]
    public void ProgressiveExponent_ReducesLowEnd()
    {
        Assert.Equal(0.25, ResponseCurve.Apply(0.5, 2.0), 10);
        Assert.Equal(0.001, ResponseCurve.Apply(0.1, 3.0), 10);
    }

    [Fact]
    public void AggressiveExponent_BoostsLowEnd()
    {
        Assert.Equal(0.5, ResponseCurve.Apply(0.25, 0.5), 10);
    }

    [Fact]
    public void Input_IsClamped()
    {
        Assert.Equal(0.0, ResponseCurve.Apply(-0.5, 1.0), 10);
        Assert.Equal(1.0, ResponseCurve.Apply(1.5, 1.0), 10);
    }

    [Fact]
    public void Exponent_IsClamped()
    {
        Assert.Equal(ResponseCurve.Apply(0.5, ResponseCurve.MinExponent), ResponseCurve.Apply(0.5, 0.0), 10);
        Assert.Equal(ResponseCurve.Apply(0.5, ResponseCurve.MaxExponent), ResponseCurve.Apply(0.5, 42.0), 10);
    }
}
