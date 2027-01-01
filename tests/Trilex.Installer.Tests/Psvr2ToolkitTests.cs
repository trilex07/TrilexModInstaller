using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using Trilex.Installer.Core;

internal static class Psvr2ToolkitTests
{
    public static async Task Run(Func<string, Func<Task>, Task> test, string testRoot)
    {
        void Check(bool value) { if (!value) throw new Exception("Toolkit assertion failed"); }
        string Fresh() { var path = Path.Combine(testRoot, "toolkit-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(path); return path; }
        (string App, string Bin, string Stage) Fixture()
        {
            var app = Fresh(); var bin = Paths.Safe(app, "SteamVR_Plug-In/bin/win64"); Directory.CreateDirectory(bin);
            var stage = Fresh();
            File.WriteAllText(Paths.Safe(bin, Psvr2Toolkit.DriverFiles[0]), "SONY ORIGINAL");
            foreach (var name in Psvr2Toolkit.DriverFiles) File.WriteAllText(Paths.Safe(stage, name), "TOOLKIT " + name);
            return (app, bin, stage);
        }
        void Refuse(Action action) { try { action(); } catch (Exception e) when (e is IOException or InvalidDataException) { return; } throw new Exception("Expected Toolkit refusal"); }
        await test("Toolkit install/reinstall preserves Sony original and backup hashes", () =>
        {
            var f = Fixture();
            Psvr2Toolkit.InstallDriver(f.App, f.Stage, () => { });
            Psvr2Toolkit.InstallDriver(f.App, f.Stage, () => { });
            Check(File.ReadAllText(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")) == "SONY ORIGINAL");
            Check(Directory.GetDirectories(f.Bin, "trilex-toolkit-backup-*").Length == 1);
            foreach (var name in Psvr2Toolkit.DriverFiles) Check(Paths.Hash(Paths.Safe(f.Bin, name)) == Paths.Hash(Paths.Safe(f.Stage, name)));
            return Task.CompletedTask;
        });
        await test("Toolkit refuses active VR before modifying files", () =>
        {
            var f = Fixture(); Refuse(() => Psvr2Toolkit.InstallDriver(f.App, f.Stage, () => throw new IOException("SteamVR running")));
            Check(File.ReadAllText(Paths.Safe(f.Bin, Psvr2Toolkit.DriverFiles[0])) == "SONY ORIGINAL");
            Check(!File.Exists(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")));
            return Task.CompletedTask;
        });
        await test("Toolkit rolls back and verifies partial driver installation", () =>
        {
            var f = Fixture();
            // Cause a late write failure after the wrapper and Sony backup have been installed.
            using (var locked = new FileStream(Paths.Safe(f.Stage, Psvr2Toolkit.DriverFiles[^1]), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var calls = 0;
                Refuse(() => Psvr2Toolkit.InstallDriver(f.App, f.Stage, () =>
                {
                    if (++calls == 2) File.Delete(Paths.Safe(f.Stage, Psvr2Toolkit.DriverFiles[1]));
                }));
            }
            Check(File.ReadAllText(Paths.Safe(f.Bin, Psvr2Toolkit.DriverFiles[0])) == "SONY ORIGINAL");
            Check(!File.Exists(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")));
            Check(!File.Exists(Paths.Safe(f.Bin, "trilex-toolkit-pending.json")));
            return Task.CompletedTask;
        });
        await test("Toolkit recovers interrupted transaction before reinstall", () =>
        {
            var f = Fixture();
            var backupName = "trilex-toolkit-backup-" + Guid.NewGuid().ToString("N");
            var backup = Paths.Safe(f.Bin, backupName); Directory.CreateDirectory(backup);
            var previous = Psvr2Toolkit.DriverFiles.Append("driver_playstation_vr2_orig.dll").ToDictionary(n => n, n => n == Psvr2Toolkit.DriverFiles[0] ? Paths.Hash(Paths.Safe(f.Bin, n)) : null);
            Paths.AtomicCopy(Paths.Safe(f.Bin, Psvr2Toolkit.DriverFiles[0]), Paths.Safe(backup, Psvr2Toolkit.DriverFiles[0]));
            var expected = Psvr2Toolkit.DriverFiles.ToDictionary(n => n, n => Paths.Hash(Paths.Safe(f.Stage, n)));
            expected["driver_playstation_vr2_orig.dll"] = previous[Psvr2Toolkit.DriverFiles[0]]!;
            Paths.AtomicCopy(Paths.Safe(f.Stage, Psvr2Toolkit.DriverFiles[0]), Paths.Safe(f.Bin, Psvr2Toolkit.DriverFiles[0]));
            Json.Write(Paths.Safe(f.Bin, "trilex-toolkit-pending.json"), new ToolkitJournal(backupName, previous, expected));
            Psvr2Toolkit.InstallDriver(f.App, f.Stage, () => { });
            Check(File.ReadAllText(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")) == "SONY ORIGINAL");
            return Task.CompletedTask;
        });
        await test("Toolkit refuses wrapper missing original Sony driver", () =>
        {
            var f = Fixture(); Paths.AtomicCopy(Paths.Safe(f.Stage, Psvr2Toolkit.DriverFiles[0]), Paths.Safe(f.Bin, Psvr2Toolkit.DriverFiles[0]));
            Refuse(() => Psvr2Toolkit.InstallDriver(f.App, f.Stage, () => { }));
            Check(!File.Exists(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")));
            return Task.CompletedTask;
        });
        await test("Toolkit discovers PSVR2 app in a second Steam library", () =>
        {
            var steam = Fresh(); var library = Fresh();
            Directory.CreateDirectory(Path.Combine(steam, "steamapps")); Directory.CreateDirectory(Path.Combine(library, "steamapps"));
            File.WriteAllText(Path.Combine(steam, "steamapps/libraryfolders.vdf"), "\"libraryfolders\" { \"1\" { \"path\" \"" + library.Replace("\\", "\\\\") + "\" } }");
            File.WriteAllText(Path.Combine(library, "steamapps/appmanifest_2580190.acf"), "\"AppState\" { \"appid\" \"2580190\" \"installdir\" \"PSVR2\" }");
            var root = Paths.Safe(library, "steamapps/common/PSVR2"); var driver = Paths.Safe(root, "SteamVR_Plug-In/bin/win64/driver_playstation_vr2.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(driver)!); File.WriteAllText(driver, "SONY");
            Check(Psvr2Toolkit.Discover([steam]).Single() == root);
            return Task.CompletedTask;
        });
        await test("Toolkit extraction rejects archive traversal", () =>
        {
            var root = Fresh(); var zip = Path.Combine(root, "unsafe.zip");
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create)) { using var w = new StreamWriter(archive.CreateEntry("../outside.dll").Open()); w.Write("bad"); }
            Refuse(() => Psvr2Toolkit.Extract(zip, Path.Combine(root, "stage")));
            Check(!File.Exists(Path.Combine(root, "outside.dll")));
            return Task.CompletedTask;
        });
        await test("Toolkit downloader refuses tampering and cleans partial files", async () =>
        {
            var root = Fresh(); var bytes = new byte[] { 1, 2, 3 }; using var http = new HttpClient(new Handler(bytes));
            var package = new ToolkitPackage("https://example.test/toolkit.zip", new string('a', 64), 3);
            var refused = false;
            try { await Psvr2Toolkit.DownloadAsync(http, package, root, default); } catch (InvalidDataException) { refused = true; }
            Check(refused && Directory.GetFiles(root).Length == 0);
            package = package with { Sha256 = Convert.ToHexString(SHA256.HashData(bytes)) };
            var cached = await Psvr2Toolkit.DownloadAsync(http, package, root, default); Check(File.ReadAllBytes(cached).SequenceEqual(bytes));
        });
        await test("Toolkit status distinguishes the Sony app, the Toolkit driver and the mod loader", () =>
        {
            var steam = Fresh(); var library = Fresh(); var local = Fresh();
            Directory.CreateDirectory(Path.Combine(steam, "steamapps")); Directory.CreateDirectory(Path.Combine(library, "steamapps"));
            File.WriteAllText(Path.Combine(steam, "steamapps/libraryfolders.vdf"), "\"libraryfolders\" { \"1\" { \"path\" \"" + library.Replace("\\", "\\\\") + "\" } }");
            File.WriteAllText(Path.Combine(library, "steamapps/appmanifest_2580190.acf"), "\"AppState\" { \"appid\" \"2580190\" \"installdir\" \"PSVR2\" }");
            var root = Paths.Safe(library, "steamapps/common/PSVR2");
            var bin = Paths.Safe(root, Psvr2Toolkit.DriverBin); Directory.CreateDirectory(bin);
            File.WriteAllText(Paths.Safe(bin, "driver_playstation_vr2.dll"), "SONY");
            var missing = Psvr2Toolkit.Inspect([steam], local);
            Check(Paths.Same(missing.AppRoot, root) && !missing.DriverInstalled);
            File.WriteAllText(Paths.Safe(bin, "driver_playstation_vr2_orig.dll"), "SONY");
            File.WriteAllText(Paths.Safe(bin, "psvr2_toolkit_capi.dll"), "CAPI");
            var loader = Paths.Safe(root, Psvr2Toolkit.CapiRelative); Directory.CreateDirectory(Path.GetDirectoryName(loader)!);
            File.WriteAllText(loader, "LOADER");
            var found = Psvr2Toolkit.Inspect([steam], local);
            Check(found.DriverInstalled && Paths.Same(found.LoaderPath, loader));
            var game = Paths.Safe(library, "steamapps/common/TinyTina");
            var ini = Paths.Safe(game, "OakGame/Binaries/Win64/WonderlandsVR.ini"); Directory.CreateDirectory(Path.GetDirectoryName(ini)!);
            File.WriteAllText(ini, "[Haptics]\r\nToolkitLoader=C:\\missing\\loader.dll\r\nOther=keep\r\n");
            var bridgeDir = Paths.Safe(game, "Binaries/Win32"); Directory.CreateDirectory(bridgeDir);
            File.WriteAllText(Paths.Safe(bridgeDir, "PreSequelPsvr2Bridge.exe"), "bridge");
            Check(Psvr2Toolkit.BindInstalledMods([steam], loader) == 2);
            var bound = new IniDocument(File.ReadAllText(ini));
            Check(bound.Get("Haptics/ToolkitLoader") == loader && bound.Get("Haptics/Other") == "keep");
            Check(File.ReadAllText(Paths.Safe(bridgeDir, Psvr2Toolkit.LoaderName)) == "LOADER");
            Check(Psvr2Toolkit.BindInstalledMods([steam], loader) == 0);
            Check(new IniDocument(File.ReadAllText(ini)).Get("Haptics/ToolkitLoader") == loader);
            return Task.CompletedTask;
        });
        (string App, string Bin, string Local, ToolkitRelease[] Known) Installed(string wrapper, string capi = "CAPI 4")
        {
            string Sha(string text) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
            var app = Fresh(); var local = Fresh(); var bin = Paths.Safe(app, Psvr2Toolkit.DriverBin); Directory.CreateDirectory(bin);
            var pointer = Paths.Safe(local, Psvr2Toolkit.AppPointer); Directory.CreateDirectory(Path.GetDirectoryName(pointer)!); File.WriteAllText(pointer, app);
            File.WriteAllText(Paths.Safe(bin, "driver_playstation_vr2.dll"), wrapper);
            File.WriteAllText(Paths.Safe(bin, "driver_playstation_vr2_orig.dll"), "SONY");
            File.WriteAllText(Paths.Safe(bin, "psvr2_toolkit_capi.dll"), capi);
            File.WriteAllText(Paths.Safe(bin, "libcrossipc.dll"), "IPC");
            return (app, bin, local, [new("1.0.0-experimental-4", Sha("DRIVER 4"), Sha("CAPI 4"), Sha("IGNITION"), Sha("IPC")), new("0.2.1", Sha("DRIVER 0.2.1"), null)]);
        }
        var mark = System.Text.Encoding.Unicode.GetBytes("driver_playstation_vr2_orig.dll");
        await test("Toolkit version: app missing, Sony driver, experimental 4 and another known release", () =>
        {
            Check(Psvr2Toolkit.ReadVersion([Fresh()], Fresh()) == new ToolkitVersion(ToolkitState.AppMissing));
            var f = Installed("DRIVER 4");
            var found = Psvr2Toolkit.ReadVersion([], f.Local, f.Known);
            Check(found == new ToolkitVersion(ToolkitState.Installed, "1.0.0-experimental-4") && found.Experimental && found.ExperimentalNumber == "4");
            // Steam restored Sony's driver but left the other Toolkit files.
            File.WriteAllText(Paths.Safe(f.Bin, "driver_playstation_vr2.dll"), "NEWER SONY");
            Check(Psvr2Toolkit.ReadVersion([], f.Local, f.Known).State == ToolkitState.NotInstalled);
            File.WriteAllText(Paths.Safe(f.Bin, "driver_playstation_vr2.dll"), "DRIVER 0.2.1");
            File.Delete(Paths.Safe(f.Bin, "psvr2_toolkit_capi.dll")); File.Delete(Paths.Safe(f.Bin, "libcrossipc.dll"));
            found = Psvr2Toolkit.ReadVersion([], f.Local, f.Known);
            Check(found == new ToolkitVersion(ToolkitState.Installed, "0.2.1") && !found.Experimental && found.ExperimentalNumber is null);
            return Task.CompletedTask;
        });
        await test("Toolkit version is read from a second Steam library", () =>
        {
            var steam = Fresh(); var library = Fresh(); var f = Installed("DRIVER 4");
            Directory.CreateDirectory(Path.Combine(steam, "steamapps")); Directory.CreateDirectory(Path.Combine(library, "steamapps/common"));
            File.WriteAllText(Path.Combine(steam, "steamapps/libraryfolders.vdf"), "\"libraryfolders\" { \"1\" { \"path\" \"" + library.Replace("\\", "\\\\") + "\" } }");
            File.WriteAllText(Path.Combine(library, "steamapps/appmanifest_2580190.acf"), "\"AppState\" { \"appid\" \"2580190\" \"installdir\" \"PSVR2\" }");
            Directory.Move(f.App, Path.Combine(library, "steamapps/common/PSVR2"));
            Check(Psvr2Toolkit.ReadVersion([steam], Fresh(), f.Known).Version == "1.0.0-experimental-4");
            return Task.CompletedTask;
        });
        await test("Toolkit version: unknown build, file version fallback, damaged and missing files", () =>
        {
            var unrecognised = new ToolkitVersion(ToolkitState.Unrecognised);
            var f = Installed(""); var driver = Paths.Safe(f.Bin, "driver_playstation_vr2.dll");
            File.WriteAllBytes(driver, [1, .. mark, 2]);
            Check(Psvr2Toolkit.ReadVersion([], f.Local, f.Known) == unrecognised);
            var versioned = typeof(Psvr2Toolkit).Assembly.Location;
            File.WriteAllBytes(driver, [.. File.ReadAllBytes(versioned), .. mark]);
            var found = Psvr2Toolkit.ReadVersion([], f.Local, f.Known);
            Check(found.State == ToolkitState.Installed && System.Diagnostics.FileVersionInfo.GetVersionInfo(versioned).ProductVersion!.StartsWith(found.Version!));
            var damaged = Installed("DRIVER 4", "DAMAGED CAPI");
            Check(Psvr2Toolkit.ReadVersion([], damaged.Local, damaged.Known) == unrecognised);
            foreach (var name in new[] { "psvr2_toolkit_capi.dll", "libcrossipc.dll", "driver_playstation_vr2_orig.dll" })
            {
                var missing = Installed("DRIVER 4"); File.Delete(Paths.Safe(missing.Bin, name));
                Check(Psvr2Toolkit.ReadVersion([], missing.Local, missing.Known) == unrecognised);
            }
            return Task.CompletedTask;
        });
        await test("Toolkit version reports unreadable files without throwing and never blocks writers", () =>
        {
            var f = Installed("DRIVER 4"); var driver = Paths.Safe(f.Bin, "driver_playstation_vr2.dll");
            using (new FileStream(driver, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Check(Psvr2Toolkit.ReadVersion([], f.Local, f.Known) == new ToolkitVersion(ToolkitState.Error));
            using (new FileStream(driver, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                Check(Psvr2Toolkit.ReadVersion([], f.Local, f.Known).State == ToolkitState.Installed);
            static IEnumerable<string> Broken() { yield return Path.GetTempPath(); throw new System.Security.SecurityException(); }
            Check(Psvr2Toolkit.ReadVersion(Broken(), f.Local, f.Known).State == ToolkitState.Error);
            return Task.CompletedTask;
        });
        await test("Toolkit release table covers the bundled driver with unique digests", () =>
        {
            Check(Psvr2Toolkit.Releases.Count(x => x.Version == Psvr2Toolkit.Version) == 1);
            Check(Psvr2Toolkit.Releases.Select(x => x.Driver).Distinct().Count() == Psvr2Toolkit.Releases.Length);
            Check(Psvr2Toolkit.Releases.SelectMany(x => x.CrossIpc.Append(x.Driver).Append(x.Capi ?? x.Driver)).All(x => x.Length == 64 && x.All(Uri.IsHexDigit)));
            return Task.CompletedTask;
        });
        if (Environment.GetEnvironmentVariable("TRILEX_PSVR2_UPSTREAM_ROOT") is string upstream)
            await test("Toolkit real upstream ZIP digests, layout and copied driver install", () =>
            {
                foreach (var (name, package) in new[] { ("driver.zip", Psvr2Toolkit.Driver), ("setup.zip", Psvr2Toolkit.Calibration), ("capi.zip", Psvr2Toolkit.CapiApps) })
                {
                    var zip = Path.Combine(upstream, name);
                    Check(new FileInfo(zip).Length == package.Bytes && Paths.Same(Paths.Hash(zip), package.Sha256));
                    var stage = Fresh(); Psvr2Toolkit.Extract(zip, stage);
                    if (name == "driver.zip")
                    {
                        var f = Fixture(); Psvr2Toolkit.InstallDriver(f.App, stage, () => { });
                        foreach (var file in Psvr2Toolkit.DriverFiles) Check(Paths.Hash(Paths.Safe(f.Bin, file)) == Paths.Hash(Paths.Safe(stage, file)));
                        Check(File.ReadAllText(Paths.Safe(f.Bin, "driver_playstation_vr2_orig.dll")) == "SONY ORIGINAL");
                        var local = Fresh(); var pointer = Paths.Safe(local, Psvr2Toolkit.AppPointer); Directory.CreateDirectory(Path.GetDirectoryName(pointer)!);
                        File.WriteAllText(pointer, f.App);
                        Check(Psvr2Toolkit.ReadVersion([], local) == new ToolkitVersion(ToolkitState.Installed, Psvr2Toolkit.Version));
                    }
                    else if(name == "setup.zip") Check(File.Exists(Paths.Safe(stage, Psvr2Toolkit.CalibrationExe)) && File.Exists(Paths.Safe(stage, "UnityPlayer.dll")));
                    else Check(Directory.GetFiles(stage,"*.exe",SearchOption.AllDirectories).Length > 0);
                }
                return Task.CompletedTask;
            });
    }
    private sealed class Handler(byte[] bytes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
    }
}
