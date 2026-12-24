namespace Trilex.Installer.Core;

// Borderlands: The Pre-Sequel (Steam 261640, UE3 x86). PreSequelVR is a d3d9 proxy in Binaries/Win32.
// The profile needs four per-PC values; the mod also requires a directory holding only its ownership marker.
public static class PreSequelRuntime
{
    public const string GameId = "presequel";
    public const string SteamAppId = "261640";
    public const string Bin = "Binaries/Win32/";
    public const string Executable = Bin + "BorderlandsPreSequel.exe";
    public const string Proxy = Bin + "d3d9.dll";
    public const string Profile = Bin + "PreSequelVR.ini";
    public const string Support = Bin + "PreSequelVR/";
    public const string Loader = Support + "openxr_loader.dll";
    public const string XrDirectory = Support + "xr";
    public const string OwnershipMarker = XrDirectory + "/.tps-xr-owned.txt";
    // Content of the shipped marker file; the mod compares it with the profile value.
    public const string OwnershipId = "6f2b8c1e4a9d4f07b3c5e8a1d2f40b76";
    // Configure computes these for this PC; the mod does not start with other values.
    public static readonly string[] ComputedKeys =
        ["Diagnostics/NativeMonoXrLoader", "Diagnostics/NativeMonoXrManifest", "Diagnostics/NativeMonoXrDirectory", "Diagnostics/NativeMonoXrOwnership"];
    // The mod's own limit for the XR directory path.
    private const int MaximumXrPath = 180;
    private static readonly string[] Documents =
        ["README-PreSequelVR.txt", "LICENSE-PreSequelVR.txt", "LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-NIS.txt", "LICENSE-TXFG.txt", "THIRD-PARTY-PSVR2.txt"];

    public static bool Target(string path)
    {
        var normal = path.Replace('\\', '/');
        return Paths.Same(normal, Proxy) || Paths.Same(normal, Profile) || Paths.Same(normal, Loader) ||
            Paths.Same(normal, OwnershipMarker) || Documents.Any(name => Paths.Same(normal, Support + name));
    }

    public static List<ModuleManifest> Configure(List<ModuleManifest> modules, string root, IEnumerable<string>? steamRoots = null)
    {
        var manifest = SteamRoots.Libraries(steamRoots ?? SteamRoots.Discover())
            .Select(library => Path.Combine(library, "steamapps", "common", "SteamVR", "steamxr_win32.json"))
            .FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("Install SteamVR before setting up Borderlands: The Pre-Sequel VR.");
        var loader = Paths.Safe(root, Loader);
        var directory = Paths.Safe(root, XrDirectory);
        if (directory.Length > MaximumXrPath)
            throw new InvalidOperationException("The game folder path is too long for the VR mod. Move the game to a shorter Steam library path.");
        // The proxy reads its profile through the ANSI Windows INI API, so a UTF-8 path would be misread.
        if (!System.Text.Ascii.IsValid(loader + directory + manifest))
            throw new InvalidOperationException("The VR mod needs English-letter (ASCII) folder names for the game and SteamVR paths.");
        return modules.Select(module => module with
        {
            Files = module.Files.Select(file => file.Kind == "ini" && Paths.Same(file.Path, Profile)
                ? file with
                {
                    IniValues = new Dictionary<string, string>(file.IniValues ?? [], StringComparer.OrdinalIgnoreCase)
                    {
                        ["Diagnostics/NativeMonoXrLoader"] = loader,
                        ["Diagnostics/NativeMonoXrManifest"] = manifest,
                        ["Diagnostics/NativeMonoXrDirectory"] = directory,
                        ["Diagnostics/NativeMonoXrOwnership"] = OwnershipId
                    }
                }
                : file).ToList()
        }).ToList();
    }
}
