namespace Trilex.Installer.Core;

public static class MarthaRuntime
{
    public const string GameId = "martha";
    public const string SteamAppId = "515960";
    public const string Bin = "MID/Binaries/Win64/";
    public const string Executable = Bin + "MID-Win64-Shipping.exe";
    public const string Proxy = Bin + "xinput1_3.dll";
    // The UE plugin would claim the session if it found a standard loader here.
    public const string Loader = Bin + "mvr_openxr_loader.dll";
    public const string Profile = Bin + "MarthaVR.ini";
    public const string Support = Bin + "MarthaVR/";
    public const string LaunchOptions = "-dx11 -nohmd -windowed -ResX=1280 -ResY=720";

    private static readonly HashSet<string> Targets = new(StringComparer.OrdinalIgnoreCase)
    {
        Proxy, Loader, Profile, Support + "README-MarthaVR.txt", Support + "LICENSE-MarthaVR.txt",
        Support + "LICENSE-MinHook.txt", Support + "LICENSE-OpenXR.txt"
    };

    public static bool Target(string path) => Targets.Contains(path.Replace('\\','/'));

    public static void Validate(GameManifest game)
    {
        if (game.Adapter != nameof(MarthaGameAdapter) || game.SteamAppId != SteamAppId ||
            game.Executable != Executable || game.ExeSha256.Count == 0 ||
            game.ExeSha256.Any(h => !PlanBuilder.ValidHash(h)) ||
            game.Modules is not [{ Id: "vr-core", Required: true } core] ||
            !Targets.SetEquals(core.Files.Where(f=>!VestRuntime.Target(f.Path)).Select(f=>f.Path)) ||
            core.Files.Count != core.Files.Select(f=>f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() ||
            core.Files.Any(f => Paths.Same(f.Path, Profile)
                ? f.Kind != "ini" || f.IniValues?.GetValueOrDefault("Simulator/Enabled") != "0"
                : f.Kind != "copy"))
            throw new InvalidDataException("Invalid Martha Is Dead VR manifest");
    }
}
