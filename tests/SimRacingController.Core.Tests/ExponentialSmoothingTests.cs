using SimRacingController.Core.Processing;
using Xunit;

namespace SimRacingController.Core.Tests;

public class ExponentialSmoothingTests
{
    [Fact]
    public void Disabled_ReturnsSampleDirectly()
    {
        var filter = new ExponentialSmoothing { TimeConstantMs = 0 };
        Assert.Equal(0.7, filter.Next(0.7, 8), 10);
    }

    [Fact]
    public void FirstSample_IsNotFiltered()
    {
        var filter = new ExponentialSmoothing { TimeConstantMs = 30 };
        Assert.Equal(1.0, filter.Next(1.0, 8), 10);
    }

    [Fact]
    public void StepOfOneTimeConstant_ReachesHalfWay()
    {
        var filter = new ExponentialSmoothing { TimeConstantMs = 10 };
        filter.Next(1.0, 8);   // prime with 1.0
        double value = filter.Next(0.0, 10); // dt == tau -> alpha = 0.5
        Assert.Equal(0.5, value, 10);
    }

    [Fact]
    public void ConstantInput_Converges()
    {
        var filter = new ExponentialSmoothing { TimeConstantMs = 20 };
        double value = 0;
        for (int i = 0; i < 200; i++)
        {
            value = filter.Next(0.6, 8);
        }

        Assert.Equal(0.6, value, 5);
    }

    [Fact]
    public void Reset_ClearsState()
    {
        var filter = new ExponentialSmoothing { TimeConstantMs = 20 };
        filter.Next(1.0, 8);
        filter.Reset();
        Assert.Null(filter.Current);
        Assert.Equal(0.0, filter.Next(0.0, 8), 10);
    }
}
