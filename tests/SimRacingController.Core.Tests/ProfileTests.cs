using SimRacingController.Core.Model;
using SimRacingController.Core.Profiles;
using Xunit;

namespace SimRacingController.Core.Tests;

public class ProfileTests
{
    [Fact]
    public void ForRole_ReturnsMatchingConfig()
    {
        var profile = new Profile();
        Assert.Same(profile.Throttle, profile.For(PedalRole.Throttle));
        Assert.Same(profile.Brake, profile.For(PedalRole.Brake));
        Assert.Same(profile.Clutch, profile.For(PedalRole.Clutch));
    }

    [Fact]
    public void ForRole_Unassigned_Throws()
    {
        var profile = new Profile();
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.For(PedalRole.Unassigned));
    }

    [Fact]
    public void Sanitize_ClampsInvalidValues()
    {
        var profile = new Profile
        {
            Name = "   ",
            PollIntervalMs = 500,
            XboxPadIndex = 9,
            Throttle = new PedalAxisConfig { AxisIndex = 12, Deadzone = 2.0, CurveExponent = -1, SmoothingMs = 5000 },
            Brake = new PedalAxisConfig { AxisIndex = -1, Deadzone = -0.5, CurveExponent = 99, SmoothingMs = -10 },
        };

        profile.Sanitize();

        Assert.Equal("Default", profile.Name);
        Assert.Equal(50, profile.PollIntervalMs);
        Assert.Null(profile.XboxPadIndex);
        Assert.Null(profile.Throttle.AxisIndex);
        Assert.Equal(0.5, profile.Throttle.Deadzone, 10);
        Assert.Equal(0.1, profile.Throttle.CurveExponent, 10);
        Assert.Equal(500, profile.Throttle.SmoothingMs, 10);
        Assert.Null(profile.Brake.AxisIndex);
        Assert.Equal(0.0, profile.Brake.Deadzone, 10);
        Assert.Equal(5.0, profile.Brake.CurveExponent, 10);
        Assert.Equal(0.0, profile.Brake.SmoothingMs, 10);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTrips()
    {
        string path = Path.Combine(Path.GetTempPath(), $"src-profile-{Guid.NewGuid():N}.json");
        try
        {
            Profile original = ProfileStore.CreateDefault("RoundTrip");
            original.OutputMode = PedalOutputMode.Sticks;
            original.XboxPadIndex = 2;
            original.Brake.AxisIndex = 5;
            original.Brake.RawMin = 123;
            original.Brake.RawMax = 60000;
            original.Brake.CurveExponent = 2.2;

            await ProfileStore.SaveAsync(original, path);
            Profile? loaded = await ProfileStore.LoadAsync(path);

            Assert.NotNull(loaded);
            Assert.Equal("RoundTrip", loaded!.Name);
            Assert.Equal(PedalOutputMode.Sticks, loaded.OutputMode);
            Assert.Equal(2, loaded.XboxPadIndex);
            Assert.Equal(5, loaded.Brake.AxisIndex);
            Assert.Equal(123, loaded.Brake.RawMin);
            Assert.Equal(60000, loaded.Brake.RawMax);
            Assert.Equal(2.2, loaded.Brake.CurveExponent, 10);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Clone_IsDeepCopy()
    {
        Profile original = ProfileStore.CreateDefault("CloneTest");
        original.Brake.AxisIndex = 3;

        Profile clone = ProfileStore.Clone(original);
        clone.Brake.AxisIndex = 7;
        clone.Name = "Changed";

        Assert.Equal(3, original.Brake.AxisIndex);
        Assert.Equal("CloneTest", original.Name);
    }

    [Fact]
    public async Task Load_MissingFile_ReturnsNull()
    {
        Assert.Null(await ProfileStore.LoadAsync(Path.Combine(Path.GetTempPath(), "does-not-exist.json")));
    }
}
