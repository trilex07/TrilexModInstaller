namespace Trilex.Installer.Core;

public static class ProcessGuardPolicy
{
    // Steam/VR tools and the extraction drive are unrelated to game writes.
    // File-level transaction checks remain authoritative for locked mod files.
    public static string? Refusal(string root, int installerPid, int pid, string name, string? path)
    {
        if(pid==installerPid)return null;
        if(File.Exists(Path.Combine(root,"OakGame","Binaries","Win64","Wonderlands.exe")))
        {
            if(!Paths.Same(name,"Wonderlands")&&!Paths.Same(name,"Wonderlands.exe")&&!Paths.Same(Path.GetFileName(path),"Wonderlands.exe"))return null;
            return $"Installation blocked by Tiny Tina's Wonderlands (PID {pid}). Close the game normally; no process will be terminated.";
        }
        if(File.Exists(Path.Combine(root,Borderlands3Runtime.Executable)))
        {
            if(!Paths.Same(name,"Borderlands3")&&!Paths.Same(name,"Borderlands3.exe")&&!Paths.Same(Path.GetFileName(path),"Borderlands3.exe"))return null;
            return $"Installation blocked by Borderlands 3 (PID {pid}). Close the game normally; no process will be terminated.";
        }
        if(File.Exists(Path.Combine(root,PreSequelRuntime.Executable)))
        {
            if(!Paths.Same(name,"BorderlandsPreSequel")&&!Paths.Same(name,"BorderlandsPreSequel.exe")&&!Paths.Same(Path.GetFileName(path),"BorderlandsPreSequel.exe"))return null;
            return $"Installation blocked by Borderlands: The Pre-Sequel (PID {pid}). Close the game normally; no process will be terminated.";
        }
        if(File.Exists(Path.Combine(root,"Bin64","Rapture_Release.exe")))
        {
            if(!Paths.Same(name,"Rapture_Release")&&!Paths.Same(name,"Rapture_Release.exe")&&!Paths.Same(Path.GetFileName(path),"Rapture_Release.exe"))return null;
            return $"Installation blocked by Everybody's Gone to the Rapture (PID {pid}). Close the game normally; no process will be terminated.";
        }
        if(File.Exists(Path.Combine(root,MarthaRuntime.Executable)))
        {
            static bool IsMartha(string? file) => Path.GetFileNameWithoutExtension(file) is { } stem &&
                (Paths.Same(stem,"MID") || Paths.Same(stem,"MID-Win64-Shipping"));
            if(!IsMartha(name) && !IsMartha(path))return null;
            return $"Installation blocked by Martha Is Dead (PID {pid}). Close the game normally.";
        }
        if(File.Exists(Path.Combine(root,CrisolRuntime.Executable)))
        {
            static bool IsCrisol(string? file) => Path.GetFileNameWithoutExtension(file) is { } stem &&
                (Paths.Same(stem,"CrisolTheaterOfIdols") || Paths.Same(stem,"CRToiPrototype-Win64-Shipping"));
            if(!IsCrisol(name) && !IsCrisol(path))return null;
            return $"Installation blocked by Crisol: Theater of Idols (PID {pid}). Close the game normally.";
        }
        if(File.Exists(Path.Combine(root,Kf3Runtime.Executable)))
        {
            static bool IsKf3(string? file) => Path.GetFileNameWithoutExtension(file) is { } stem && Paths.Same(stem,Kf3Runtime.ProcessName);
            if(!IsKf3(name) && !IsKf3(path))return null;
            return $"Installation blocked by Killing Floor 3 (PID {pid}). Close the game normally.";
        }
        if(File.Exists(Path.Combine(root,Trepang2Runtime.Executable)))
        {
            if(!Paths.Same(name,"CPPFPS-Win64-Shipping")&&!Paths.Same(name,"CPPFPS-Win64-Shipping.exe")&&!Paths.Same(Path.GetFileName(path),"CPPFPS-Win64-Shipping.exe"))return null;
            return $"Installation blocked by Trepang2 (PID {pid}). Close the game normally; no process will be terminated.";
        }
        if(File.Exists(Path.Combine(root,"DarknessII.exe")))
        {
            if(!Paths.Same(name,"DarknessII") && !Paths.Same(name,"DarknessII.exe") &&
               !Paths.Same(Path.GetFileName(path),"DarknessII.exe"))return null;
            return $"Installation blocked by The Darkness II (PID {pid}). Close the game normally; no process will be terminated.";
        }
        var gameName=name.Equals("Singularity",StringComparison.OrdinalIgnoreCase)||
            name.Equals("Singularity.exe",StringComparison.OrdinalIgnoreCase);
        var gamePath=path is not null&&Path.GetFileName(path.Replace('\\','/'))
            .Equals("Singularity.exe",StringComparison.OrdinalIgnoreCase);
        if(!gameName&&!gamePath)return null;
        return $"Installation blocked by Singularity (PID {pid}). Path: {path??"unavailable"}. Close the game normally; no process will be terminated.";
    }
}
