namespace Trilex.Installer.Core;

public static class Trepang2Runtime
{
    public const string GameId = "trepang2";
    public const string SteamAppId = "1164940";
    public const string Bin = "CPPFPS/Binaries/Win64/";
    public const string Executable = Bin + "CPPFPS-Win64-Shipping.exe";
    public const string Proxy = Bin + "xinput1_3.dll";
    public const string Loader = Bin + "openxr_loader.dll";
    public const string Dlss = Bin + "nvngx_dlss.dll";
    public const string Profile = Bin + "Trepang2VR.ini";
    public const string Support = Bin + "Trepang2VR/";

    private static readonly string[] SupportFiles =
    [
        "README-Trepang2VR.txt",
        "LICENSE-Trepang2VR.txt",
        "LICENSE-OpenXR.txt",
        "LICENSE-MinHook.txt",
        "LICENSE-NVIDIA-RTX-SDK.txt",
        "LICENSE-TXFG.txt",
        "THIRD-PARTY-PSVR2.txt"
    ];

    public static bool Target(string path) =>
        Paths.Same(path, Proxy) ||
        Paths.Same(path, Loader) ||
        Paths.Same(path, Dlss) ||
        Paths.Same(path, Profile) ||
        SupportFiles.Any(name => Paths.Same(path, Support + name));

    public static List<ModuleManifest> Configure(List<ModuleManifest> modules, string root)
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return modules.Select(module => module with
        {
            Files = module.Files.Select(file => file.Kind == "ini" && Paths.Same(file.Path, Profile)
                ? file with
                {
                    IniValues = new Dictionary<string, string>(file.IniValues ?? [], StringComparer.OrdinalIgnoreCase)
                    {
                        ["Triggers/ToolkitLoader"] = Psvr2ClientRuntime.LoaderPath(localData)
                    }
                }
                : file).ToList()
        }).ToList();
    }
}
