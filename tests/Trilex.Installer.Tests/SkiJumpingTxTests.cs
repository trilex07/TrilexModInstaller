using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Trilex.Installer.Core;

internal static class SkiJumpingTxTests
{
    private sealed class FixtureHandler(Func<Stream> open) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Check(request.RequestUri!.AbsoluteUri ==
                $"https://github.com/trilex07/TrilexModInstaller/releases/download/ski-tx-{SkiJumpingTx.Version}/SkiJumpingTX-{SkiJumpingTx.Version}-Win64.zip");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(open()) });
        }
    }

    private sealed class InlineProgress(Action<SkiJumpingProgress> report) : IProgress<SkiJumpingProgress>
    {
        public void Report(SkiJumpingProgress value) => report(value);
    }

    private static void Check(bool value, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? expression = null)
    {
        if (!value) throw new Exception($"Ski Jumping TX check failed: {expression}");
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static byte[] Package(string? extra)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            string root = $"SkiJumpingTX-{SkiJumpingTx.Version}/";
            zip.CreateEntry(root);
            zip.CreateEntry(root + "Windows/");
            zip.CreateEntry(root + "Profile/DemoLato/");
            using (var file = zip.CreateEntry(root + "Ski Jumping TX.exe").Open()) file.WriteByte(1);
            using (var file = zip.CreateEntry(root + "Windows/Skoki.exe").Open()) file.WriteByte(2);
            if (extra != null) zip.CreateEntry(root + extra);
        }
        return buffer.ToArray();
    }

    public static async Task Run(string testRoot)
    {
        string FreshParent() => Directory.CreateDirectory(Path.Combine(testRoot, "ski-" + Guid.NewGuid().ToString("N"))).FullName;
        var languageHome = FreshParent();
        var polish = new System.Globalization.CultureInfo("pl-PL");
        var other = new System.Globalization.CultureInfo("de-DE");
        Check(InstallerLanguage.Load(languageHome,polish)=="pl");
        Check(InstallerLanguage.Load(languageHome,other)=="en");
        var prefs = Path.Combine(languageHome,"preferences.json");
        Json.Write(prefs,new Dictionary<string,string>{{"text","pl"},{"voice","en"},{"ui","missing"}});
        Check(InstallerLanguage.Load(languageHome,polish)=="pl");
        InstallerLanguage.Save(languageHome,"en");
        Check(InstallerLanguage.Load(languageHome,polish)=="en");
        InstallerLanguage.Save(languageHome,"pl");
        Check(InstallerLanguage.Load(languageHome,other)=="pl");
        var kept=Json.Read<Dictionary<string,string>>(prefs);
        Check(kept["text"]=="pl" && kept["voice"]=="en");
        File.WriteAllText(prefs,"{");
        Check(InstallerLanguage.Load(languageHome,other)=="en");
        var parent = FreshParent();
        var game = SkiJumpingTx.InstallPath(parent);
        var package = Package(null);

        async Task Install(byte[] bytes, string? hash = null, IProgress<SkiJumpingProgress>? progress = null, CancellationToken token = default)
        {
            using var http = new HttpClient(new FixtureHandler(() => new MemoryStream(bytes)));
            await SkiJumpingTx.InstallCoreAsync(parent, progress, token, http, hash ?? Hash(bytes), Hash([1]), Hash([2]));
        }

        async Task Reject(Func<Task> run)
        {
            try { await run(); }
            catch (Exception e) when (e is IOException or InvalidDataException) { return; }
            throw new Exception("Expected unsafe Ski Jumping TX install to fail");
        }

        await Reject(() => Install(package, new string('0', 64)));
        await Reject(() => Install(Package("../escape.txt")));
        await Reject(() => Install(Package("WINDOWS/skoki.exe")));
        var source = Path.Combine(parent, $"SkiJumpingTX-{SkiJumpingTx.Version}-Win64.zip");
        File.WriteAllBytes(source, package);
        using (var offline = new HttpClient(new FixtureHandler(() => throw new Exception("Unexpected network request"))))
        {
            await Reject(() => SkiJumpingTx.InstallCoreAsync(parent, null, default, offline,
                new string('0', 64), Hash([1]), Hash([2]), source));
            Check(Directory.EnumerateFileSystemEntries(parent).Single() == source);
            var local = FreshParent();
            var progress = new List<SkiJumpingProgress>();
            await SkiJumpingTx.InstallCoreAsync(local, new InlineProgress(progress.Add), default, offline,
                Hash(package), Hash([1]), Hash([2]), source);
            Check(progress.Any(p => p.Stage == "local" && p.Completed == package.Length));
            Check(progress[^1] == new SkiJumpingProgress("extract", 2, 2));
            Check(Paths.Hash(source) == Hash(package));
            Paths.AssertNoLinks(local);
            Directory.Delete(local, true);
        }
        File.Delete(source);
        foreach (var stage in new[] { "download", "extract" })
        {
            using var cts = new CancellationTokenSource();
            var cancel = new InlineProgress(p => { if (p.Stage == stage && p.Completed > 0) cts.Cancel(); });
            try { await Install(package, progress: cancel, token: cts.Token); throw new Exception("Cancellation ignored."); }
            catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
            Check(!Directory.EnumerateFileSystemEntries(parent).Any());
        }

        var events = new List<SkiJumpingProgress>();
        await Install(package, progress: new InlineProgress(events.Add));
        Check(events.Any(p => p.Stage == "download" && p.Completed == package.Length));
        Check(events[^1] == new SkiJumpingProgress("extract", 2, 2));
        Check(Directory.Exists(Path.Combine(game, "Profile", "DemoLato")));
        Check(!SkiJumpingTx.IsInstalled(parent));
        var player = Directory.CreateDirectory(Path.Combine(game, "Profile", "Gracz")).FullName;
        var save = Path.Combine(player, "career.sav");
        File.WriteAllText(save, "preserve");
        await Reject(() => Install(package));
        Check(File.ReadAllText(save) == "preserve");
        foreach (var vr in new[] { true, false })
        {
            var info = SkiJumpingTx.StartInfo(game, vr);
            Check(info.WorkingDirectory == game && info.FileName == Path.Combine(game, "Ski Jumping TX.exe"));
            Check(info.Arguments == (vr ? "-vr" : "-novr") && !info.UseShellExecute);
        }
        foreach (var (prompts, args) in new[]
        {
            (SkiJumpingTx.VrPrompts.Auto, "-vr"),
            (SkiJumpingTx.VrPrompts.Sense, "-vr -SkokiSense"),
            (SkiJumpingTx.VrPrompts.Touch, "-vr -SkokiTouch")
        })
        {
            Check(SkiJumpingTx.StartInfo(game, true, prompts).Arguments == args);
            Check(SkiJumpingTx.StartInfo(game, false, prompts).Arguments == "-novr");
        }
        Paths.AssertNoLinks(parent);
        Directory.Delete(parent, true);

        async Task VerifyRelease(string? zip)
        {
            var fresh = FreshParent();
            using var http = zip == null ? CatalogService.CreateHttpClient() :
                new HttpClient(new FixtureHandler(() => throw new Exception("Local ZIP attempted network access")));
            await SkiJumpingTx.InstallCoreAsync(fresh, null, default, http,
                SkiJumpingTx.ArchiveSha256, SkiJumpingTx.LauncherSha256, SkiJumpingTx.BootstrapSha256, zip, SkiJumpingTx.RadioSha256);
            Check(File.Exists(Path.Combine(SkiJumpingTx.InstallPath(fresh), "Windows/Skoki/Content/Music/Radio450.pcm")));
            Check(SkiJumpingTx.IsInstalled(fresh));
            Check(Directory.EnumerateFileSystemEntries(fresh).Single() == SkiJumpingTx.InstallPath(fresh));
            if (OperatingSystem.IsWindows())
            {
                var desktop = Directory.CreateDirectory(Path.Combine(fresh, "MockDesktop")).FullName;
                SkiJumpingTx.CreateShortcut(fresh, desktop);
                // The second call reads back target, arguments, working directory and icon.
                SkiJumpingTx.CreateShortcut(fresh, desktop);
                Check(Directory.EnumerateFiles(desktop).Count() == 2);
                Check(File.Exists(Path.Combine(desktop,"Ski Jumping TX.lnk")) && File.Exists(Path.Combine(desktop,"Ski Jumping TX VR.lnk")));
            }
            var publicLast = Path.Combine(fresh, "SkiJumpingTX-9.2.2");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), publicLast);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == publicLast);
            var publicNine = Path.Combine(fresh, "SkiJumpingTX-9.0.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), publicNine);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == publicNine);
            var localEight = Path.Combine(fresh, "SkiJumpingTX-8.0.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), localEight);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == localEight);
            var localSeven = Path.Combine(fresh, "SkiJumpingTX-7.0.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), localSeven);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == localSeven);
            var localFour = Path.Combine(fresh, "SkiJumpingTX-6.4.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), localFour);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == localFour);
            var localSix = Path.Combine(fresh, "SkiJumpingTX-6.0.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), localSix);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == localSix);
            var prior = Path.Combine(fresh, "SkiJumpingTX-5.9.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), prior);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == prior);
            var recent = Path.Combine(fresh, "SkiJumpingTX-1.1.0");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), recent);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == recent);
            var previous = Path.Combine(fresh, "SkiJumpingTX-0.35.3");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), previous);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == previous);
            var legacy = Path.Combine(fresh, "SkiJumpingTX-0.35.2");
            Directory.Move(SkiJumpingTx.InstallPath(fresh), legacy);
            Check(SkiJumpingTx.IsInstalled(fresh) && SkiJumpingTx.InstallPath(fresh) == legacy);
            Console.WriteLine($"Verified Ski Jumping TX {SkiJumpingTx.Version} from {zip ?? "GitHub"} SHA-256 {SkiJumpingTx.ArchiveSha256}");
            Paths.AssertNoLinks(fresh);
            Directory.Delete(fresh, true);
        }
        if (Environment.GetEnvironmentVariable("SKITX_TEST_ZIP") is { Length: > 0 } path) await VerifyRelease(path);
        if (Environment.GetEnvironmentVariable("SKITX_TEST_REMOTE") == "1") await VerifyRelease(null);
    }
}
