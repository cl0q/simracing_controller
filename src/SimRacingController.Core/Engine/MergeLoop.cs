using System.Diagnostics;
using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Model;
using SimRacingController.Core.Output;
using SimRacingController.Core.Processing;

namespace SimRacingController.Core.Engine;

/// <summary>
/// The real-time heart of the app. Runs on a dedicated thread:
/// reads the Xbox pad and the pedals, processes the pedal axes, merges
/// everything and submits the result to the virtual pad sink.
/// </summary>
public sealed class MergeLoop : IDisposable
{
    private readonly IPedalAxisSource? _pedals;
    private readonly IGamepadSource? _pad;
    private readonly IGamepadSink _sink;
    private readonly PedalAxisProcessor _throttle;
    private readonly PedalAxisProcessor _brake;
    private readonly PedalAxisProcessor _clutch;
    private readonly object _profileLock = new();

    private Profile _profile;
    private Thread? _thread;
    private volatile bool _running;
    private volatile MergeLoopStats _stats = new(0, PedalOutputs.Neutral, PadState.Neutral, null, DateTime.MinValue);

    private int[]? _lastAxes;

    public MergeLoop(IPedalAxisSource? pedals, IGamepadSource? pad, IGamepadSink sink, Profile profile)
    {
        _pedals = pedals;
        _pad = pad;
        _sink = sink;
        _profile = profile;

        _throttle = new PedalAxisProcessor(profile.Throttle);
        _brake = new PedalAxisProcessor(profile.Brake);
        _clutch = new PedalAxisProcessor(profile.Clutch);
    }

    public bool IsRunning => _running;

    public MergeLoopStats Stats => _stats;

    /// <summary>Hot-swaps the active profile while the loop runs.</summary>
    public void UpdateProfile(Profile profile)
    {
        profile.Sanitize();
        lock (_profileLock)
        {
            _profile = profile;
            _throttle.SetConfig(profile.Throttle);
            _brake.SetConfig(profile.Brake);
            _clutch.SetConfig(profile.Clutch);
        }
    }

    public void Start()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        _thread = new Thread(Run)
        {
            Name = "SimRacing MergeLoop",
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
        };
        _thread.Start();
    }

    public void Stop()
    {
        _running = false;
        _thread?.Join(TimeSpan.FromSeconds(2));
        _thread = null;

        // Leave the virtual pad in a clean neutral state.
        try
        {
            _sink.Send(PadState.Neutral);
        }
        catch
        {
            // Sink may already be gone; nothing to clean up.
        }
    }

    public void Dispose()
    {
        Stop();
        _pedals?.Dispose();
        _pad?.Dispose();
        _sink.Dispose();
    }

    private void Run()
    {
        var stopwatch = Stopwatch.StartNew();
        double previousTickMs = 0;
        double rateHz = 0;
        string? lastError = null;
        DateTime lastErrorUtc = DateTime.MinValue;

        while (_running)
        {
            double nowMs = stopwatch.Elapsed.TotalMilliseconds;
            double dtMs = previousTickMs == 0 ? 8 : Math.Clamp(nowMs - previousTickMs, 0.1, 100);
            previousTickMs = nowMs;

            try
            {
                PadState pad = PadState.Neutral;
                if (_pad is not null && _pad.TryRead(out PadState padState))
                {
                    pad = padState;
                }

                PedalOutputs pedals = ProcessPedals(dtMs);

                Profile profile;
                lock (_profileLock)
                {
                    profile = _profile;
                }

                PadState merged = MergeEngine.Merge(pad, pedals, profile.OutputMode);
                _sink.Send(merged);

                double instantHz = 1000.0 / dtMs;
                rateHz = rateHz == 0 ? instantHz : (rateHz * 0.9) + (instantHz * 0.1);
                lastError = null;

                _stats = new MergeLoopStats(rateHz, pedals, merged, lastError, lastErrorUtc);
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
                lastErrorUtc = DateTime.UtcNow;
                _stats = new MergeLoopStats(rateHz, PedalOutputs.Neutral, PadState.Neutral, lastError, lastErrorUtc);
                Thread.Sleep(25);
            }

            // Pace the loop. Sleep granularity is coarse on Windows, so allow
            // the interval to undershoot slightly rather than drifting.
            int pollIntervalMs;
            lock (_profileLock)
            {
                pollIntervalMs = _profile.PollIntervalMs;
            }

            double elapsed = stopwatch.Elapsed.TotalMilliseconds - nowMs;
            int sleepMs = (int)(pollIntervalMs - elapsed);
            if (sleepMs > 1)
            {
                Thread.Sleep(sleepMs);
            }
            else
            {
                Thread.SpinWait(10);
            }
        }
    }

    private PedalOutputs ProcessPedals(double dtMs)
    {
        if (_pedals is null)
        {
            return PedalOutputs.Neutral;
        }

        if (_pedals.TryReadAxes(out int[]? axes))
        {
            _lastAxes = axes;
        }
        else if (_lastAxes is null)
        {
            return PedalOutputs.Neutral;
        }

        // On a transient read failure we keep the last axes; a disconnected
        // pedal shows up via Stats.LastError instead of a hard jump to zero.
        axes = _lastAxes;

        return new PedalOutputs(
            ProcessOne(_throttle, axes, dtMs),
            ProcessOne(_brake, axes, dtMs),
            ProcessOne(_clutch, axes, dtMs));
    }

    private static double ProcessOne(PedalAxisProcessor processor, int[] axes, double dtMs)
    {
        int? index = processor.Config.AxisIndex;
        if (index is null || index < 0 || index >= axes.Length)
        {
            return 0;
        }

        return processor.Process(axes[index.Value], dtMs);
    }
}
