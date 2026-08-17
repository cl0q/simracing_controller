using System.Runtime.InteropServices;
using SimRacingController.Core.Engine;
using SimRacingController.Core.Model;
using SimRacingController.Core.Profiles;
using SimRacingController.Devices;

namespace SimRacingController.App;

/// <summary>
/// Headless mode for debugging on the target machine:
/// SimRacingController.exe --console [profile.json]
/// Prints merged pedal output and loop rate until Ctrl+C.
/// </summary>
internal static class ConsoleRunner
{
    private const int AttachParentProcess = -1;

    public static int Run(string[] args)
    {
        if (!AttachConsole(AttachParentProcess))
        {
            AllocConsole();
        }

        Console.WriteLine();
        Console.WriteLine("SimRacing Controller — headless mode (Ctrl+C to exit)");

        Profile profile = LoadProfileArg(args) ?? ProfileStore.CreateDefault("Default");
        Console.WriteLine($"Profile: {profile.Name} (output: {profile.OutputMode})");

        using DirectInputPedalSource? pedals = DirectInputPedalSource.OpenAuto(DeviceSetup.ParseGuid(profile.PedalDeviceGuid));
        if (pedals is null)
        {
            Console.WriteLine("WARNING: no pedal device found — pedals will read as released.");
        }
        else
        {
            Console.WriteLine($"Pedals : {pedals.Description}");
        }

        using XInputPadSource? pad = XInputPadSource.OpenAuto(profile.XboxPadIndex);
        if (pad is null)
        {
            Console.WriteLine("WARNING: no Xbox controller found — pad input will be neutral.");
        }
        else
        {
            Console.WriteLine($"Pad    : {pad.Description}");
        }

        ViGEmPadSink sink;
        try
        {
            sink = new ViGEmPadSink();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR: could not create the virtual pad: {ex.Message}");
            Console.WriteLine("Install the ViGEmBus driver first (see docs/SETUP.md).");
            return 1;
        }

        using (sink)
        {
            Console.WriteLine($"Output : {sink.Description}");
            Console.WriteLine();

            using var loop = new MergeLoop(pedals, pad, sink, profile);
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            loop.Start();

            while (!cts.Token.IsCancellationRequested)
            {
                MergeLoopStats stats = loop.Stats;
                string error = stats.LastError is { } message ? $"ERROR: {message}" : "ok";
                Console.Write(
                    $"\rT {stats.Pedals.Throttle * 100,5:F1}% | B {stats.Pedals.Brake * 100,5:F1}% | C {stats.Pedals.Clutch * 100,5:F1}% | {stats.RateHz,5:F0} Hz | {error}          ");
                Thread.Sleep(200);
            }

            loop.Stop();
        }

        Console.WriteLine();
        Console.WriteLine("Bye.");
        return 0;
    }

    private static Profile? LoadProfileArg(string[] args)
    {
        string? path = args.FirstOrDefault(a => !a.StartsWith("--") && File.Exists(a));
        if (path is null)
        {
            return null;
        }

        try
        {
            return ProfileStore.LoadAsync(path).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"WARNING: could not load profile '{path}': {ex.Message}");
            return null;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AllocConsole();
}
