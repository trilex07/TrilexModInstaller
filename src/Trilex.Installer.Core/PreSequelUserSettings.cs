using System.Text;

namespace Trilex.Installer.Core;

// The two settings PreSequelVR needs outside the game folder:
// the engine config gets the double-wide stereo render size (previous values are recorded and put back on
// uninstall unless something changed them since), and a first installation gets starting VR options.
public static class PreSequelUserSettings
{
    public sealed record SettingChange(string Section, string Key, string? Before, string Applied);
    public sealed record SettingsRecord(string Config, List<SettingChange> Changes);

    private static readonly (string Section, string Key, string Value)[] Engine =
    [
        ("SystemSettings", "ResX", "5008"),
        ("SystemSettings", "ResY", "2816"),
        ("SystemSettings", "Fullscreen", "False"),
        ("SystemSettings", "WindowedFullscreen", "True"),
        ("SystemSettings", "AmbientOcclusion", "False"),
        ("SystemSettings", "StaticDecals", "False"),
        ("SystemSettings", "DynamicDecals", "False"),
        ("SystemSettings", "Distortion", "False"),
        ("SystemSettings", "DepthOfField", "False"),
        ("WinDrv.WindowsClient", "MaxAllowableResolutionX", "5008"),
        ("WinDrv.WindowsClient", "MaxAllowableResolutionY", "2816")
    ];

    public const string VrSettingsDefaults =
        "[VRSettings]\r\nNisOn=1\r\nNisSharpnessPct=70\r\nCinemaWidthCm=0\r\nCinemaDistanceCm=0\r\nCinema3DStrengthPct=100\r\n" +
        "Cinema3DWidthCm=320\r\nHudPanelWidthCm=100\r\nAimPitchDeg=-5\r\nAimYawDeg=6\r\nAimPitchRifleDeg=0\r\nAimPitchTwoHandDeg=0\r\n" +
        "VehicleCameraMode=0\r\nVehicleSteeringMode=0\r\n[Optimization]\r\nTxrfgOptProfile=3\r\nTxrfgFrameGen=0\r\nTxrfgCrossGpu=0\r\n" +
        "TxrfgVisMask=0\r\nTxrfgGpuBudgetMs=0.0\r\nTxrfgFrameGenMode=0\r\nDlaaEnabled=0\r\nDlaaHighPreset=0\r\nDlaaJitter=0\r\n";

    public static string EngineConfig(string documents) =>
        Path.Combine(documents, "My Games", "Borderlands The Pre-Sequel", "WillowGame", "Config", "WillowEngine.ini");
    private static string StateDirectory(string localAppData) => Paths.Safe(localAppData, "Trilex/PreSequelVR");
    private static string RecordPath(string localAppData) => Path.Combine(StateDirectory(localAppData), "engine-settings.json");

    public static void RequireGameConfig(string documents)
    {
        if (!File.Exists(EngineConfig(documents)))
            throw new InvalidOperationException("Start Borderlands: The Pre-Sequel once from Steam, close it, then install the VR mod. Missing file: " + EngineConfig(documents));
    }

    public static void Apply(string documents, string localAppData)
    {
        RequireGameConfig(documents);
        var config = EngineConfig(documents);
        Directory.CreateDirectory(StateDirectory(localAppData));
        var recordPath = RecordPath(localAppData);
        var previous = File.Exists(recordPath) ? Json.Read<SettingsRecord>(recordPath) : null;
        // Written, not File.Copy: the backup must not inherit a read-only attribute and block the next backup.
        if (previous is null) File.WriteAllBytes(Path.Combine(StateDirectory(localAppData), "WillowEngine.before-vr.ini"), File.ReadAllBytes(config));
        var lines = Read(config, out var encoding);
        var changes = new List<SettingChange>();
        foreach (var (section, key, value) in Engine)
        {
            var current = Get(lines, section, key);
            var earlier = previous?.Changes.FirstOrDefault(c => c.Section == section && c.Key == key);
            // Keep the pre-VR value across updates; a value changed since then becomes the new one to restore.
            var before = earlier is not null && current == earlier.Applied ? earlier.Before : current;
            Set(lines, section, key, value);
            changes.Add(new(section, key, before, value));
        }
        // Record first: an interrupted write must still know what to put back.
        Json.Write(recordPath, new SettingsRecord(config, changes));
        Write(config, lines, encoding);
    }

    public static void Restore(string documents, string localAppData)
    {
        var recordPath = RecordPath(localAppData);
        if (!File.Exists(recordPath)) return;
        var record = Json.Read<SettingsRecord>(recordPath);
        var config = EngineConfig(documents);
        if (File.Exists(config))
        {
            var lines = Read(config, out var encoding);
            var changed = false;
            foreach (var (section, key, before, applied) in record.Changes)
            {
                if (!Engine.Any(e => e.Section == section && e.Key == key) || Get(lines, section, key) != applied || before == applied) continue;
                Set(lines, section, key, before); changed = true;
            }
            if (changed) Write(config, lines, encoding);
        }
        File.Delete(recordPath);
    }

    // An existing file belongs to the player and is never touched.
    public static bool SeedVrSettings(string localAppData)
    {
        var path = Paths.Safe(localAppData, "PreSequelVR/vr-settings.ini");
        if (File.Exists(path)) return false;
        Paths.AtomicBytes(path, Encoding.ASCII.GetBytes(VrSettingsDefaults));
        return true;
    }

    // Unreal configs repeat keys in other sections, so edits stay inside the named section and every other byte is kept.
    private static List<string> Read(string path, out Encoding encoding)
    {
        var bytes = File.ReadAllBytes(path);
        var wide = bytes is [0xFF, 0xFE, ..];
        encoding = wide ? Encoding.Unicode : Encoding.Latin1;
        var offset = wide ? 2 : 0;
        return encoding.GetString(bytes, offset, bytes.Length - offset).Split('\n').ToList();
    }

    private static void Write(string path, List<string> lines, Encoding encoding)
    {
        var body = encoding.GetBytes(string.Join('\n', lines));
        var bytes = encoding.CodePage == Encoding.Unicode.CodePage ? [0xFF, 0xFE, .. body] : body;
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReadOnly) != 0) File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        // Not Paths.AtomicBytes: a Documents folder redirected to OneDrive is a reparse point and must keep working.
        var temp = path + ".trilex-" + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
            File.SetAttributes(path, attributes);
        }
    }

    private static (int Start, int End) Section(List<string> lines, string section)
    {
        var start = lines.FindIndex(l => l.Trim().Equals('[' + section + ']', StringComparison.OrdinalIgnoreCase));
        if (start < 0) return (-1, -1);
        var end = lines.FindIndex(start + 1, l => l.TrimStart().StartsWith('['));
        return (start, end < 0 ? lines.Count : end);
    }

    private static bool IsKey(string line, string key)
    {
        var equals = line.IndexOf('=');
        return equals > 0 && line[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase);
    }

    private static string? Get(List<string> lines, string section, string key)
    {
        var (start, end) = Section(lines, section);
        for (var i = end - 1; i > start && start >= 0; i--)
            if (IsKey(lines[i], key)) return lines[i][(lines[i].IndexOf('=') + 1)..].TrimEnd('\r');
        return null;
    }

    private static void Set(List<string> lines, string section, string key, string? value)
    {
        var ending = lines.Count > 1 && lines[0].EndsWith('\r') ? "\r" : "";
        var (start, end) = Section(lines, section);
        if (start < 0)
        {
            if (value is null) return;
            if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
            lines.Add('[' + section + ']' + ending); lines.Add(key + "=" + value + ending); lines.Add("");
            return;
        }
        var found = false;
        for (var i = end - 1; i > start; i--)
        {
            if (!IsKey(lines[i], key)) continue;
            found = true;
            if (value is null) lines.RemoveAt(i);
            else lines[i] = key + "=" + value + (lines[i].EndsWith('\r') ? "\r" : "");
        }
        if (!found && value is not null) lines.Insert(start + 1, key + "=" + value + ending);
    }
}
