using System.Diagnostics;

namespace Trilex.Installer.Core;

// Crisol: Theater of Idols (Steam 1790930, UE 5.5 x64). A launcher script starts the game with the VERSION proxy
// and checks every file against install-manifest.json, so the file set and the game build are exact.
public static class CrisolRuntime
{
    public const string GameId = "crisol";
    public const string SteamAppId = "1790930";
    public const string Bin = "CRToiPrototype/Binaries/Win64/";
    public const string Executable = Bin + "CRToiPrototype-Win64-Shipping.exe";
    public const string Bootstrap = "CrisolTheaterOfIdols.exe";
    public const string Proxy = Bin + "version.dll";
    public const string Support = "CrisolVR/";
    public const string Launcher = Support + "Launch-CrisolVR.ps1";

    // InputProfile.ini, Logs and Backups belong to the player and are never package files.
    private static readonly HashSet<string> Targets = new(StringComparer.OrdinalIgnoreCase)
    {
        Proxy, Launcher, Support + "install-manifest.json", Support + "crisol_startup_owner.exe",
        Support + "crisol_observer_control.exe", Support + "crisol_steamvr_pacing.exe", Support + "openxr_loader.dll",
        Support + "README-CrisolVR.txt", Support + "LICENSE-OpenVR.txt", Support + "LICENSE-OpenXR.txt",
        Support + "LICENSE-AMD-FidelityFX.txt"
    };

    public static bool Target(string path) => Targets.Contains(path.Replace('\\','/'));

    public static string PowerShell => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
        "WindowsPowerShell","v1.0","powershell.exe");

    // For a player who starts the game from the Steam library.
    public static string SteamLaunchOptions(string root) =>
        $"\"{PowerShell}\" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{Paths.Safe(root,Launcher)}\" %command%";

    public static ProcessStartInfo StartInfo(string root)
    {
        var start = new ProcessStartInfo(PowerShell){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetFullPath(root)};
        foreach (var argument in new[]{"-NoProfile","-ExecutionPolicy","Bypass","-WindowStyle","Hidden","-File",
                     Paths.Safe(root,Launcher),Paths.Safe(root,Bootstrap)})
            start.ArgumentList.Add(argument);
        return start;
    }

    public static void Validate(GameManifest game)
    {
        if (game.Adapter != nameof(CrisolGameAdapter) || game.SteamAppId != SteamAppId ||
            game.Executable != Executable || game.ExeSha256.Count == 0 ||
            game.ExeSha256.Any(h => !PlanBuilder.ValidHash(h)) ||
            game.Modules is not [{ Id: "vr-core", Required: true } core] ||
            !Targets.SetEquals(core.Files.Where(f=>!VestRuntime.Target(f.Path)).Select(f=>f.Path)) ||
            core.Files.Count != core.Files.Select(f=>f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() ||
            core.Files.Any(f => f.Kind != "copy"))
            throw new InvalidDataException("Invalid Crisol VR manifest");
    }
}
