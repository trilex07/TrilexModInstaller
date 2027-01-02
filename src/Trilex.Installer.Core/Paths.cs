using System.Security.Cryptography;

namespace Trilex.Installer.Core;

public static class Paths
{
    public static string Hash(string path) { using var file = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(file)); }
    public static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    public static string? HashOrNull(string path) => File.Exists(path) ? Hash(path) : null;
    // Safe and, on the disk, no link on the way. For everything that reads or writes a file.
    public static string Safe(string root, string relative)
    {
        var full = Inside(root, relative);
        AssertNoLinks(full);
        return full;
    }
    // The rules for the text of a path alone. Enough for a catalog, which names hundreds of files of games that may not be there.
    public static string Inside(string root, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || relative.Contains(':') || relative.StartsWith('/') || relative.StartsWith('\\') || Path.IsPathRooted(relative)) throw new InvalidDataException("Unsafe relative path");
        var parts = relative.Replace('\\','/').Split('/');
        foreach (var part in parts)
        {
            if (part is "" or "." or ".." || part.EndsWith('.') || part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || System.Text.RegularExpressions.Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) throw new InvalidDataException("Invalid path component");
        }
        var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(fullRoot, Path.Combine(parts)));
        if (!full.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Path escapes root");
        return full;
    }
    public static void AssertNoLinks(string path)
    {
        var current = Path.GetFullPath(path);
        while (!string.IsNullOrEmpty(current))
        {
            if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("Reparse point is not allowed in installation paths");
            current = Path.GetDirectoryName(current)!;
        }
    }
    public static bool DarknessFontTarget(string path)=>
        new[]{"B.Font.cache","B.Font.toc","H.Font.cache","H.Font.toc"}
            .Any(name=>Same(path,"Cache.DLC/PCPatchManifests/Cache.Windows/"+name));
    public static bool DarknessAssetTarget(string path)=>DarknessFontTarget(path)||
        Same(path,"Cache.DLC/PCPatchManifests/Cache.Windows/H.Script.cache")||Same(path,"Cache.DLC/PCPatchManifests/Cache.Windows/H.Script.toc");
    public static bool DarknessTextTarget(string path)=>Same(path,"Cache.Windows/H.Misc.cache")||Same(path,"Cache.Windows/H.Misc.toc");
    public static bool WonderlandsTarget(string path)=>new[]{"xinput1_3.dll","openxr_loader.dll","nvngx_dlss.dll","nvngx_dlssg.dll","licenses/NVIDIA/LICENSE.txt","licenses/NVIDIA/THIRD-PARTY-NOTICES.txt","WonderlandsVR.ini","LICENSE-WonderlandsVR.txt","LICENSE-MinHook.txt","LICENSE-OpenXR.txt","THIRD-PARTY-PSVR2.txt"}.Any(name=>Same(path,"OakGame/Binaries/Win64/"+name));
    // RaptureVR: proxy, OpenXR loader, profile, notices and the VR panel art (Bin64/RaptureVR-ui). Nothing else.
    public static readonly string[] RaptureUiArt={"panel_bg.png","header.png","button_normal.png","button_hover.png","button_selected.png","button_accent.png","controllers.png",
        "icon_walk.png","icon_turn.png","icon_snap.png","icon_eye.png","icon_screen.png","icon_recentre.png","icon_sharpen.png","icon_vignette.png","icon_controls.png","icon_reset.png"};
    public static bool RaptureTarget(string path)=>new[]{"dinput8.dll","openxr_loader.dll","RaptureVR.ini","LICENSE-RaptureVR.txt","LICENSE-OpenXR.txt","nvngx_dlss.dll","LICENSE-NVIDIA-RTX-SDK.txt"}.Any(name=>Same(path,"Bin64/"+name))||
        RaptureUiArt.Any(name=>Same(path,"Bin64/RaptureVR-ui/"+name));
    private static readonly string[] Borderlands3UiArt =
    [
        "arrow_left.png", "arrow_right.png", "background.png", "btn_circle.png", "btn_create.png",
        "btn_cross.png", "btn_l1.png", "btn_l2.png", "btn_l3.png", "btn_options.png",
        "btn_r1.png", "btn_r2.png", "btn_r3.png", "btn_square.png", "btn_triangle.png",
        "button_hover.png", "button_normal.png", "button_pressed.png", "close_x.png", "decorative_panel.png",
        "frame.png", "header_controls.png", "header_vr_settings.png", "icon_adaptive_triggers.png", "icon_comfort.png",
        "icon_controls.png", "icon_foveation.png", "icon_frame_generation.png", "icon_graphics.png", "icon_handedness.png",
        "icon_hands_hud.png", "icon_left_controller.png", "icon_left_stick.png", "icon_recenter.png", "icon_right_controller.png",
        "icon_right_stick.png", "icon_smooth_turn.png", "icon_snap_turn.png", "icon_turn_speed.png", "icon_upscaling.png",
        "icon_vehicles.png", "icon_vignette.png", "mech_joystick_atlas.png", "mech_joystick_left.png", "mech_joystick_right.png",
        "selector_field.png", "slider_knob.png", "slider_track_base.png", "slider_track_fill.png", "tab_active.png",
        "tab_hover.png", "tab_normal.png", "toggle_off.png", "toggle_on.png"
    ];
    public static bool Borderlands3Target(string path) =>
        Same(path, Borderlands3Runtime.Bin + "xinput1_3.dll") ||
        Same(path, Borderlands3Runtime.Profile) || Same(path, Borderlands3Runtime.Loader) ||
        new[] {"README-Borderlands3VR.txt", "LICENSE-OpenXR.txt", "LICENSE-MinHook.txt", "LICENSE-TXFG.txt", "nvngx_dlss.dll", "LICENSE-NVIDIA-RTX-SDK.txt"}
            .Any(name => Same(path, Borderlands3Runtime.Bin + "BL3VR/" + name)) ||
        Borderlands3UiArt.Any(name => Same(path, Borderlands3Runtime.Bin + "vrui/" + name));

    public static void AllowedTarget(string relative)
    {
        var norm = relative.Replace('\\','/');
        // Source-owned, catalog-hash-pinned PSVR2 IPC helper is an explicit
        // runtime dependency. Never permit replacing the game/other EXEs.
        var triggerHelper=string.Equals(norm,"Binaries/SingularityPsvr2Bridge.exe",StringComparison.OrdinalIgnoreCase);
        if (VestRuntime.Target(norm)) return;
        if (WonderlandsTarget(norm)||Borderlands3Target(norm)||RaptureTarget(norm)||Trepang2Runtime.Target(norm)||MarthaRuntime.Target(norm)||CrisolRuntime.Target(norm)||Kf3Runtime.Target(norm)||DarknessHandsInstall.IsTarget(norm)) return;
        if (Same(norm,"d3d9.dll") || Same(norm,"Darkness2VR.ini") || Same(norm,"openxr_loader.dll") || Same(norm,"Darkness2VR-diagnostic.ini") || DarknessAssetTarget(norm) || DarknessTextureInstall.IsTarget(norm) || DarknessTextTarget(norm)) return;
        if (norm.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) && !triggerHelper || norm.StartsWith("saves/",StringComparison.OrdinalIgnoreCase) || !(norm.StartsWith("Binaries/",StringComparison.OrdinalIgnoreCase) || norm.StartsWith("RvGame/",StringComparison.OrdinalIgnoreCase))) throw new InvalidDataException("Target is not a mod installation path");
    }
    public static void AtomicBytes(string target, byte[] bytes)
    {
        AssertNoLinks(target); Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + ".trilex-" + Guid.NewGuid().ToString("N") + ".tmp";
        try { using (var f = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { f.Write(bytes); f.Flush(true); } File.Move(temp,target,true); }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }
    public static void AtomicCopy(string source,string target)
    {
        AssertNoLinks(source);AssertNoLinks(target);Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp=target+".trilex-"+Guid.NewGuid().ToString("N")+".tmp";
        try{using(var input=File.OpenRead(source))using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){input.CopyTo(output);output.Flush(true);}File.Move(temp,target,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
