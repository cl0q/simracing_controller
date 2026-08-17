using System.Text.Json;
using System.Text.Json.Serialization;
using SimRacingController.Core.Model;

namespace SimRacingController.Core.Profiles;

/// <summary>
/// Loads and saves profiles as JSON under %AppData%/SimRacingController/profiles.
/// </summary>
public static class ProfileStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string ProfilesDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SimRacingController",
        "profiles");

    public static Profile CreateDefault(string name = "Default")
    {
        var profile = new Profile { Name = name };
        profile.Sanitize();
        return profile;
    }

    /// <summary>
    /// Assetto Corsa style: pedals on the stick Y axes for 16-bit resolution.
    /// Steering stays on the left stick X axis; assign axes in AC's control options.
    /// </summary>
    public static Profile CreateAssettoCorsa()
    {
        var profile = new Profile
        {
            Name = "Assetto Corsa",
            OutputMode = PedalOutputMode.Sticks,
        };
        profile.Sanitize();
        return profile;
    }

    /// <summary>
    /// GTA 5 / Online: pedals on the triggers (XInput layout the game expects),
    /// slightly softer brake curve because GTA braking is very sensitive.
    /// </summary>
    public static Profile CreateGta5()
    {
        var profile = new Profile
        {
            Name = "GTA 5 Online",
            OutputMode = PedalOutputMode.Triggers,
        };
        profile.Brake.CurveExponent = 1.4;
        profile.Brake.SmoothingMs = 40;
        profile.Sanitize();
        return profile;
    }

    /// <summary>
    /// Writes the built-in profile templates into the profiles directory
    /// on first launch (never overwrites user-modified files).
    /// </summary>
    public static async Task EnsureBuiltInProfilesAsync()
    {
        foreach (Profile profile in new[] { CreateDefault(), CreateAssettoCorsa(), CreateGta5() })
        {
            string path = GetProfilePath(profile.Name);
            if (!File.Exists(path))
            {
                await SaveAsync(profile, path);
            }
        }
    }

    public static string GetProfilePath(string name)
    {
        string safe = string.Join("_", name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        if (safe.Length == 0)
        {
            safe = "profile";
        }

        return Path.Combine(ProfilesDirectory, safe + ".json");
    }

    public static IReadOnlyList<string> ListProfileFiles()
    {
        if (!Directory.Exists(ProfilesDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .EnumerateFiles(ProfilesDirectory, "*.json")
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static async Task SaveAsync(Profile profile, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string json = JsonSerializer.Serialize(profile, JsonOptions);
        await File.WriteAllTextAsync(path, json);
    }

    public static async Task<Profile?> LoadAsync(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        string json = await File.ReadAllTextAsync(path);
        Profile? profile = JsonSerializer.Deserialize<Profile>(json, JsonOptions);
        profile?.Sanitize();
        return profile;
    }

    /// <summary>Deep clone used when editing the live profile in the UI.</summary>
    public static Profile Clone(Profile profile)
    {
        string json = JsonSerializer.Serialize(profile, JsonOptions);
        Profile clone = JsonSerializer.Deserialize<Profile>(json, JsonOptions)!;
        clone.Sanitize();
        return clone;
    }
}
