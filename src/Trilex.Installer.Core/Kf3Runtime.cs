using System.Diagnostics;

namespace Trilex.Installer.Core;

// Killing Floor 3 (Steam 1430190, UE 5.4 x64), offline solo only. Nothing goes beside the game's own programs: the launcher
// finds the headset, runs the game from KF3VR/session (links to the installed files plus the mod) and removes that folder.
public static class Kf3Runtime
{
    public const string GameId = "killingfloor3";
    public const string SteamAppId = "1430190";
    public const string ProcessName = "NightfallClient-Win64-Shipping";
    public const string Executable = "Nightfall/Binaries/Win64/" + ProcessName + ".exe";
    public const string Support = "KF3VR/";
    public const string Launcher = Support + "Launch-KF3VR.ps1";
    public const string Session = Support + "session";

    // The player's settings and logs are in %LOCALAPPDATA%\KF3VR and never in the package.
    private static readonly HashSet<string> Targets = new(StringComparer.OrdinalIgnoreCase)
    {
        Launcher, Support + "Play-KF3VR.cmd", Support + "kf3vr.dll", Support + "openxr_loader.dll",
        Support + "kf3vr_headset_probe.exe", Support + "kf3vr_settings.ini", Support + "kf3vr_buttons.ini",
        Support + "README-KF3VR.txt", Support + "LICENSE-OpenXR.txt", Support + "LICENSE-AMD-FidelityFX.txt"
    };

    public static bool Target(string path) => Targets.Contains(path.Replace('\\','/'));

    // With a window of its own: the launcher says there what it found and what is missing.
    public static ProcessStartInfo StartInfo(string root)
    {
        var start = new ProcessStartInfo(CrisolRuntime.PowerShell){UseShellExecute=false,WorkingDirectory=Path.GetFullPath(root)};
        foreach (var argument in new[]{"-NoProfile","-ExecutionPolicy","Bypass","-File",Paths.Safe(root,Launcher)})
            start.ArgumentList.Add(argument);
        return start;
    }

    // A session that ended without its launcher leaves links to the game's folders behind. Only the links go, never what they show.
    public static void ClearSession(string root)
    {
        Paths.AssertNoLinks(Path.Combine(Path.GetFullPath(root),"KF3VR"));
        Remove(new DirectoryInfo(Path.Combine(Path.GetFullPath(root),"KF3VR","session")));

        static void Remove(DirectoryInfo folder)
        {
            if (!folder.Exists) return;
            if ((folder.Attributes & FileAttributes.ReparsePoint) == 0)
                foreach (var entry in folder.EnumerateFileSystemInfos())
                    if (entry is DirectoryInfo inner) Remove(inner); else entry.Delete();
            folder.Delete();
        }
    }

    public static void Validate(GameManifest game)
    {
        if (game.Adapter != nameof(Kf3GameAdapter) || game.SteamAppId != SteamAppId ||
            game.Executable != Executable || game.ExeSha256.Count == 0 ||
            game.ExeSha256.Any(h => !PlanBuilder.ValidHash(h)) ||
            game.Modules is not [{ Id: "vr-core", Required: true } core] ||
            !Targets.SetEquals(core.Files.Where(f=>!VestRuntime.Target(f.Path)).Select(f=>f.Path)) ||
            core.Files.Count != core.Files.Select(f=>f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() ||
            core.Files.Any(f => f.Kind != "copy"))
            throw new InvalidDataException("Invalid Killing Floor 3 VR manifest");
    }
}
