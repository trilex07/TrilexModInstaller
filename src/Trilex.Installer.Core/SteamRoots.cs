using Microsoft.Win32;

namespace Trilex.Installer.Core;

public static class SteamRoots
{
    public static IEnumerable<string> Discover()
    {
        if(!OperatingSystem.IsWindows())yield break;
        using var key=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        if(key?.GetValue("SteamPath") is string path)yield return path;
        using var machine=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
        if(machine?.GetValue("InstallPath") is string other)yield return other;
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
    }

    public static IEnumerable<string> Libraries(IEnumerable<string> steamRoots)
    {
        var libraries=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var root in steamRoots.Where(Directory.Exists))
        {
            libraries.Add(Path.GetFullPath(root));
            var vdf=Path.Combine(root,"steamapps","libraryfolders.vdf");if(!File.Exists(vdf))continue;
            Dictionary<string,object> parsed;try{parsed=Vdf.Parse(File.ReadAllText(vdf));}catch(InvalidDataException){continue;}
            if(parsed.GetValueOrDefault("libraryfolders") is Dictionary<string,object> entries)
                foreach(var (key,value) in entries)if(int.TryParse(key,out _)){if(value is Dictionary<string,object> child && child.GetValueOrDefault("path") is string path)libraries.Add(path);else if(value is string old)libraries.Add(old);}
        }
        return libraries;
    }

    public static string? FindCover(IEnumerable<string> steamRoots, string appId)
    {
        if (string.IsNullOrWhiteSpace(appId) || appId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in steamRoots)
        {
            if (string.IsNullOrWhiteSpace(root)) continue;
            string cache;
            try
            {
                var full = Path.GetFullPath(root);
                if (!seen.Add(full) || !Directory.Exists(full)) continue;
                cache = Path.Combine(full, "appcache", "librarycache");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { continue; }
            if (!Directory.Exists(cache)) continue;
            var appDir = Path.Combine(cache, appId);
            string[]? subDirs = null;
            if (Directory.Exists(appDir))
            {
                try { subDirs = [.. Directory.GetDirectories(appDir).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)]; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { subDirs = null; }
            }
            foreach (var candidate in EnumerateCoverCandidates(cache, appDir, appId, subDirs))
            {
                if (File.Exists(candidate)) return candidate;
            }
        }
        return null;
    }

    private static IEnumerable<string> EnumerateCoverCandidates(string cache, string appDir, string appId, string[]? subDirs)
    {
        yield return Path.Combine(appDir, "library_hero.jpg");
        if (subDirs is not null)
            foreach (var sub in subDirs) yield return Path.Combine(sub, "library_hero.jpg");
        yield return Path.Combine(cache, appId + "_library_hero.jpg");
        yield return Path.Combine(appDir, "header.jpg");
        yield return Path.Combine(appDir, "library_header.jpg");
        if (subDirs is not null)
        {
            foreach (var sub in subDirs) yield return Path.Combine(sub, "library_header.jpg");
            foreach (var sub in subDirs) yield return Path.Combine(sub, "header.jpg");
        }
    }
}
