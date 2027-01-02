using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;

[assembly: InternalsVisibleTo("Trilex.Installer.Tests")]

namespace Trilex.Installer.Core;

public sealed record SkiJumpingProgress(string Stage, long Completed, long Total, bool Radio = false);

public static class SkiJumpingTx
{
    public const string Version = "9.2.4";
    public const string ArchiveSha256 = "AD2EA74F70B79C1B0D29DDD887EFB58035EF632E6FC3FE81E211C45B74B1C543";
    public const string LauncherSha256 = "4F51B3D7986879E913E64E9FE411630DF42E74E1D58CD09551F8528EFE4D2C7A";
    public const string BootstrapSha256 = "1E4760C7D9FBA4F14AA430B86CA5611FF7E5AA56FE3A574C6DC994366A0F7664";
    private const string Folder = "SkiJumpingTX-" + Version;
    private const string Launcher = "Ski Jumping TX.exe";
    private const string Bootstrap = "Windows/Skoki.exe";
    private const long GiB = 1L << 30;
    private static readonly Uri Asset = new($"https://github.com/trilex07/TrilexModInstaller/releases/download/ski-tx-{Version}/{Folder}-Win64.zip");
    private static string LocalPackage => Path.Combine(AppContext.BaseDirectory, Folder + "-Win64.zip");
    internal const string RadioSha256 = "1077BA4988A53DD0B606B6FEC7189F8F87E173B5EC6EFD3FC83886280CFC757D";
    private const string RadioFile = Folder + "-TXRadio.zip";
    public static bool LocalPackageAvailable => File.Exists(LocalPackage) && File.Exists(Path.Combine(AppContext.BaseDirectory, RadioFile));

    public static string DefaultParent => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Trilex", "Games");

    public static string InstallPath(string parent)
    {
        if (!Path.IsPathFullyQualified(parent)) throw new ArgumentException("Choose an absolute installation folder.");
        var current = Path.Combine(Path.GetFullPath(parent), Folder);
        if (Directory.Exists(current)) return current;
        foreach (var legacy in new[] { "SkiJumpingTX-9.2.2", "SkiJumpingTX-9.0.0", "SkiJumpingTX-8.0.0", "SkiJumpingTX-7.0.0", "SkiJumpingTX-6.4.0", "SkiJumpingTX-6.0.0", "SkiJumpingTX-5.9.0", "SkiJumpingTX-5.8.0", "SkiJumpingTX-5.7.0", "SkiJumpingTX-5.6.0", "SkiJumpingTX-4.5.0", "SkiJumpingTX-2.1.1", "SkiJumpingTX-1.1.0", "SkiJumpingTX-0.35.3", "SkiJumpingTX-0.35.2" })
        {
            var migrated = Path.Combine(Path.GetFullPath(parent), legacy);
            if (!Directory.Exists(migrated)) continue;
            Paths.AssertNoLinks(migrated);
            if (Matches(migrated, LauncherSha256, BootstrapSha256)) return migrated;
        }
        return current;
    }

    private static bool Matches(string root, string launcherHash, string bootstrapHash) =>
        Paths.Same(Paths.HashOrNull(Paths.Safe(root, Launcher)), launcherHash) &&
        Paths.Same(Paths.HashOrNull(Paths.Safe(root, Bootstrap)), bootstrapHash);

    public static bool IsInstalled(string parent)
    {
        try { return Matches(InstallPath(parent), LauncherSha256, BootstrapSha256); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }

    public enum VrPrompts { Auto, Sense, Touch }

    private static string PCArguments(string root)
    {
        try
        {
            var profile = Path.Combine(root, "Profile", "Gracz");
            var active = Path.Combine(profile, "Skoki-Aktywny-v1.txt");
            if (File.Exists(active))
            {
                string slot = File.ReadAllText(active);
                if (slot.Length != 1 || slot[0] < '0' || slot[0] > '7') return "-novr";
                if (slot != "0") profile = Path.Combine(profile, "Skoki-Gracze", (slot[0]-'0'+1).ToString("00", System.Globalization.CultureInfo.InvariantCulture));
            }
            var ini = Path.Combine(profile, "SkokiPlayback.ini");
            if (!File.Exists(ini)) return "-novr";
            Paths.AssertNoLinks(ini);
            bool video = false;
            string selected = "";
            foreach (var raw in File.ReadLines(ini))
            {
                string line = raw.Trim();
                if (line.StartsWith('[')) video = line.Equals("[Video]", StringComparison.OrdinalIgnoreCase);
                int eq = line.IndexOf('=');
                if (video && eq > 0 && line[..eq].Trim().Equals("MonitorFG", StringComparison.OrdinalIgnoreCase))
                    selected = line[(eq+1)..].Trim();
            }
            if (selected is "1" or "2") return "-novr -nohmd";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) {}
        return "-novr";
    }


    internal static ProcessStartInfo StartInfo(string root, bool vr, VrPrompts prompts = VrPrompts.Auto) => new(Path.Combine(root, Launcher))
    {
        WorkingDirectory = root,
        UseShellExecute = false,
        Arguments = !vr ? PCArguments(root) : prompts switch
        {
            VrPrompts.Sense => "-vr -SkokiSense",
            VrPrompts.Touch => "-vr -SkokiTouch",
            _ => "-vr"
        }
    };

    private static string VerifiedRoot(string parent) => IsInstalled(parent) ? InstallPath(parent) :
        throw new InvalidOperationException("The Ski Jumping TX launcher or game executable is missing or changed. Choose a verified installation.");

    public static void Launch(string parent, bool vr, VrPrompts prompts = VrPrompts.Auto)
    {
        using var process = Process.Start(StartInfo(VerifiedRoot(parent), vr, prompts));
    }

    [SupportedOSPlatform("windows")]
    public static void CreateDesktopShortcut(string parent) =>
        CreateShortcut(parent, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));

    [SupportedOSPlatform("windows")]
    internal static void CreateShortcut(string parent, string desktop)
    {
        CreateModeShortcut(parent, desktop, "Ski Jumping TX", "-nohmd");
        CreateModeShortcut(parent, desktop, "Ski Jumping TX VR", "-vr");
    }

    [SupportedOSPlatform("windows")]
    private static void CreateModeShortcut(string parent, string desktop, string name, string args)
    {
        var root = VerifiedRoot(parent);
        if (!Directory.Exists(desktop)) throw new IOException("Windows desktop folder is unavailable.");
        var target = Path.Combine(root, Launcher);
        var temp = Path.Combine(desktop, $".ski-{Guid.NewGuid():N}.lnk");
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true)!)!;
        try
        {
            var file = Path.Combine(desktop, name + ".lnk");
            for (int attempt = 0; File.Exists(file); attempt++)
            {
                dynamic existing = shell.CreateShortcut(file);
                try
                {
                    string icon = existing.IconLocation;
                    if (Paths.Same((string)existing.TargetPath, target) &&
                        (string)existing.Arguments == args &&
                        Paths.Same((string)existing.WorkingDirectory, root) &&
                        (Paths.Same(icon, target + ",0") || Paths.Same(icon, target + ", 0"))) return;
                }
                finally { Marshal.FinalReleaseComObject(existing); }
                if (attempt > 0) throw new IOException("Both Ski Jumping TX shortcut names are already in use.");
                file = Path.Combine(desktop, $"{name} {Version}.lnk");
            }
            dynamic link = shell.CreateShortcut(temp);
            try
            {
                link.TargetPath = target;
                link.Arguments = args;
                link.WorkingDirectory = root;
                link.IconLocation = target + ",0";
                link.Description = "Ski Jumping TX";
                link.Save();
            }
            finally { Marshal.FinalReleaseComObject(link); }
            File.Move(temp, file);
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
            File.Delete(temp);
        }
    }

    public static Task InstallAsync(string parent, IProgress<SkiJumpingProgress>? progress, CancellationToken token,
        bool localOnly = false) =>
        Task.Run(async () =>
        {
            using var http = CatalogService.CreateHttpClient();
            try
            {
                await InstallCoreAsync(parent, progress, token, http, ArchiveSha256, LauncherSha256, BootstrapSha256,
                    localOnly || LocalPackageAvailable ? LocalPackage : null, RadioSha256);
            }
            catch (OperationCanceledException e) when (!token.IsCancellationRequested)
            { throw new IOException("The download timed out. Check your connection and try again.", e); }
            catch (HttpRequestException e)
            { throw new IOException($"Could not download Ski Jumping TX from GitHub ({e.StatusCode?.ToString() ?? "network error"}). Please retry later.", e); }
            catch (UnauthorizedAccessException e)
            { throw new IOException("Choose a folder where your account can write game files.", e); }
        }, token);

    internal static async Task InstallCoreAsync(string parent, IProgress<SkiJumpingProgress>? progress,
        CancellationToken token, HttpClient http, string archiveHash, string launcherHash, string bootstrapHash,
        string? localPackage = null, string? radioHash = null)
    {
        token.ThrowIfCancellationRequested();
        var destination = InstallPath(parent);
        Paths.AssertNoLinks(destination);
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException("The game folder already exists. Choose another location to keep your existing game and saves.");
        if (archiveHash.Length != 64) throw new InvalidOperationException("This installer has no release checksum. Download the official installer.");
        var staging = Path.Combine(Path.GetDirectoryName(destination)!, ".ski-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var game = Path.Combine(staging, Folder);
            var buffer = new byte[256 * 1024];
            async Task Unpack(Uri url, string hash, string? file, IProgress<SkiJumpingProgress>? status)
            {
                // Hold the same handle through verification and extraction. Never modify the local package.
                if (file != null) Paths.AssertNoLinks(file);
                using (var zipFile = file != null
                    ? new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous)
                    : new FileStream(Path.Combine(staging, "game.zip"), FileMode.CreateNew,
                        FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.Asynchronous | FileOptions.DeleteOnClose))
                {
                    if (file != null)
                        await VerifyAsync(zipFile, zipFile.Length, null, hash, buffer, status, token);
                    else
                        await DownloadAsync(http, url, zipFile, hash, buffer, status, token);
                    zipFile.Position = 0;
                    using var archive = new ZipArchive(zipFile, ZipArchiveMode.Read, true);
                    await ExtractAsync(archive, game, buffer, status, token);
                }
            }
            await Unpack(Asset, archiveHash, localPackage, progress);
            if (radioHash != null)
            {
                var radio = localPackage == null ? null : Path.Combine(Path.GetDirectoryName(localPackage)!, RadioFile);
                await Unpack(new Uri(Asset, RadioFile), radioHash, radio, progress == null ? null : new RadioProgress(progress));
            }
            if (!Matches(game, launcherHash, bootstrapHash)) throw new InvalidDataException("Game executable verification failed.");
            token.ThrowIfCancellationRequested();
            Paths.AssertNoLinks(destination);
            Directory.Move(game, destination);
        }
        finally
        {
            Paths.AssertNoLinks(staging);
            Directory.Delete(staging, true);
        }
    }

    private sealed class RadioProgress(IProgress<SkiJumpingProgress> sink) : IProgress<SkiJumpingProgress>
    {
        public void Report(SkiJumpingProgress item) => sink.Report(item with { Radio = true });
    }

    private static async Task DownloadAsync(HttpClient http, Uri url, Stream output, string expected, byte[] buffer,
        IProgress<SkiJumpingProgress>? progress, CancellationToken token)
    {
        using var response = await ReleaseTransport.SendAsync(http, url, 0, token);
        response.EnsureSuccessStatusCode();
        long length = response.Content.Headers.ContentLength ?? 0;
        if (response.Content.Headers.ContentType?.MediaType == "text/html")
            throw new InvalidDataException("GitHub did not return the expected game archive.");
        using var input = await response.Content.ReadAsStreamAsync(token);
        await VerifyAsync(input, length, output, expected, buffer, progress, token);
    }

    private static async Task VerifyAsync(Stream input, long length, Stream? output, string expected, byte[] buffer,
        IProgress<SkiJumpingProgress>? progress, CancellationToken token)
    {
        if (length > 2 * GiB) throw new InvalidDataException("Game archive exceeds the size limit.");
        var stage = output == null ? "local" : "download";
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        long written = 0;
        var refresh = Stopwatch.StartNew();
        progress?.Report(new(stage, 0, length));
        while (true)
        {
            if (output != null) timeout.CancelAfter(TimeSpan.FromSeconds(90));
            int n = await input.ReadAsync(buffer, timeout.Token);
            if (n == 0) break;
            written += n;
            if (written > 2 * GiB) throw new InvalidDataException("Game archive exceeds the size limit.");
            hash.AppendData(buffer, 0, n);
            if (output != null) await output.WriteAsync(buffer.AsMemory(0, n), token);
            if (refresh.ElapsedMilliseconds >= 80)
            {
                progress?.Report(new(stage, written, length));
                refresh.Restart();
            }
        }
        progress?.Report(new(stage, written, length));
        token.ThrowIfCancellationRequested();
        if ((length != 0 && written != length) || !Paths.Same(Convert.ToHexString(hash.GetHashAndReset()), expected))
            throw new InvalidDataException(output == null
                ? "The local Ski Jumping TX ZIP failed SHA-256 verification. Replace it with the original package."
                : "The download failed SHA-256 verification. Please download the game again.");
    }

    private static async Task ExtractAsync(ZipArchive zip, string game, byte[] buffer,
        IProgress<SkiJumpingProgress>? progress, CancellationToken token)
    {
        if (zip.Entries.Count is 0 or > 100000) throw new InvalidDataException("Unexpected game file count.");
        long total = 0, completed = 0;
        foreach (var entry in zip.Entries)
        {
            if (entry.Length < 0 || entry.Length > 16 * GiB - total) throw new InvalidDataException("Game archive exceeds the extraction limit.");
            total += entry.Length;
        }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var refresh = Stopwatch.StartNew();
        progress?.Report(new("extract", 0, total));
        foreach (var entry in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            var name = entry.FullName.Replace('\\','/');
            if (!name.StartsWith(Folder + "/", StringComparison.Ordinal) ||
                !seen.Add(name.TrimEnd('/')) || ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000 ||
                (entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Unexpected game archive layout, duplicate or link.");
            if (name == Folder + "/") continue;
            var target = Paths.Safe(game, name[(Folder.Length + 1)..].TrimEnd('/'));
            if (name.EndsWith('/'))
            {
                Directory.CreateDirectory(target);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input = entry.Open();
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, true);
            long remaining = entry.Length;
            int n;
            while ((n = await input.ReadAsync(buffer, token)) > 0)
            {
                remaining -= n;
                if (remaining < 0) throw new InvalidDataException("Game file exceeds its declared length.");
                await output.WriteAsync(buffer.AsMemory(0, n), token);
                completed += n;
                if (completed == total || refresh.ElapsedMilliseconds >= 80)
                {
                    progress?.Report(new("extract", completed, total));
                    refresh.Restart();
                }
            }
            if (remaining != 0) throw new InvalidDataException("Incomplete game file.");
        }
    }
}
