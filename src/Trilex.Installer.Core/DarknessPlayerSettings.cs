using System.Text;

namespace Trilex.Installer.Core;

// The Darkness II mod saves its in-game menu to the same INI that ships as a package file.
// These values move to the new file; everything else follows the release.
public static class DarknessPlayerSettings
{
    // Written by the VR menu, except DoubleTapX, which the shipped file invites the player to edit.
    // The language keys are left out: they must match the resources installed by this plan.
    private static readonly string[] Keys =
    [
        "VRSettings/NIS", "VRSettings/NISPercent", "VRSettings/Supersampling", "VRSettings/HeadRelativeMovement",
        "VRSettings/AimIndicator", "VRSettings/WeaponLaser", "VRSettings/CinemaMode",
        "VRSettings/LeftHanded", "VRSettings/SwapSticks", "VRSettings/ScreenHeight", "VRSettings/ScreenDistance",
        "Input/TentacleControllerGuide", "Input/TentacleButtonThrow", "Input/DoubleTapX"
    ];

    public static bool Owns(string gameId, string path) => gameId == "darkness2" && Paths.Same(path, "Darkness2VR.ini");

    public static void CarryOver(string gameId, string path, string live, string prepared)
    {
        if (!Owns(gameId, path) || !File.Exists(live)) return;
        var text = File.ReadAllText(live);
        if (text.Contains('\0')) return;
        var ini = new IniDocument(File.ReadAllText(prepared));
        var changed = false;
        try
        {
            var player = new IniDocument(text);
            foreach (var key in Keys)
                if (player.Get(key) is { } value && value != ini.Get(key)) { ini.Set(key, value); changed = true; }
        }
        catch (InvalidDataException) { return; } // Damaged file: the release profile replaces it.
        if (changed) Paths.AtomicBytes(prepared, Encoding.UTF8.GetBytes(ini.ToString()));
    }
}
