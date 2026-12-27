using System.Diagnostics;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

internal static partial class Psvr2ToolkitSetup
{
    private static bool Running(string name)
    {
        var processes = Process.GetProcessesByName(name);
        try { return processes.Length > 0; }
        finally { foreach (var process in processes) process.Dispose(); }
    }
    private static void RequireIdle(string root)
    {
        foreach (var name in new[] { "vrserver", "vrmonitor", "vrcompositor", "vrstartup", "PSVR2Toolkit.UnitySetup" })
            if (Running(name)) throw new IOException("Close SteamVR / PSVR2 Toolkit UnitySetup and try again. Zamknij SteamVR / PSVR2 Toolkit UnitySetup i spróbuj ponownie.");
        var appProcesses = Directory.EnumerateFiles(root, "*.exe", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension).Where(name => !string.IsNullOrEmpty(name)).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var name in appProcesses)
            if (Running(name!)) throw new IOException("Close the PlayStation VR2 App and try again. Zamknij aplikację PlayStation VR2 i spróbuj ponownie. (" + name + ")");
    }

    public static async Task Offer(HttpClient http, string home, bool polish, bool offline, Action<string> status, Action installClients, CancellationToken ct)
    {
        string T(string pl, string en) => polish ? pl : en;
        if (!Ask(polish, T(
            "Czy używasz PSVR2 i chcesz zainstalować składniki eye trackingu i haptyki? Możesz potem osobno wybrać instalację sterownika Toolkit.",
            "Do you use PSVR2 and want to install the eye tracking and haptics clients? You can choose whether to install the Toolkit driver separately."))) return;
        ct.ThrowIfCancellationRequested();
        installClients();
        if (!Ask(polish, T(
            "Czy używasz PSVR2 i chcesz zainstalować bezpłatny PSVR2 Toolkit?\n\nWersja: " + Psvr2Toolkit.Version + " (dołączona do instalatora, eksperymentalna). Dodaje eye tracking i haptykę. Zamknij SteamVR i aplikację PlayStation VR2. Oryginalny sterownik Sony zostanie zachowany.\n\nŹródło: github.com/BnuuySolutions/PSVR2Toolkit",
            "Do you use PSVR2 and want to install the free PSVR2 Toolkit?\n\nVersion: " + Psvr2Toolkit.Version + " (included with this installer, experimental). Adds eye tracking and haptics. Close SteamVR and the PlayStation VR2 App. The original Sony driver will be preserved.\n\nSource: github.com/BnuuySolutions/PSVR2Toolkit")))
        {
            Publish(status, polish);
            return;
        }
        if (!await InstallDriver(http, home, polish, offline, status, ct)) return;
        if (!Ask(polish, T("PSVR2 Toolkit jest zainstalowany. Czy skalibrować eye tracking teraz?",
            "PSVR2 Toolkit is installed. Calibrate eye tracking now?"))) return;
        await LaunchCalibration(http, home, polish, offline, status, ct);
    }

    public static async Task Calibrate(HttpClient http, string home, bool polish, bool offline, Action<string> status, Action installClients, CancellationToken ct)
    {
        string T(string pl, string en) => polish ? pl : en;
        var sight = Psvr2Toolkit.Inspect(SteamRoots.Discover(), LocalApp());
        if (!sight.DriverInstalled)
        {
            if (!Ask(polish, T(
                "PSVR2 Toolkit nie jest włączony. Zainstalować sterownik " + Psvr2Toolkit.Version + " i potem uruchomić kalibrację oczu?",
                "PSVR2 Toolkit is not active. Install driver " + Psvr2Toolkit.Version + " and then start eye calibration?"))) return;
            installClients();
            if (!await InstallDriver(http, home, polish, offline, status, ct)) return;
        }
        else installClients();
        Publish(status, polish);
        await LaunchCalibration(http, home, polish, offline, status, ct);
    }

    public static void Locate(bool polish, Action<string> status, Action installClients)
    {
        string T(string pl, string en) => polish ? pl : en;
        var dialog = new OpenFolderDialog { Title = T("Wskaż folder PlayStation VR2 App albo folder z psvr2_toolkit_capi_loader.dll", "Select the PlayStation VR2 App folder or the folder that contains psvr2_toolkit_capi_loader.dll") };
        if (dialog.ShowDialog(Application.Current.MainWindow) != true) return;
        var folder = dialog.FolderName;
        var local = LocalApp();
        if (Psvr2Toolkit.IsAppRoot(folder))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Paths.Safe(local, Psvr2Toolkit.AppPointer))!);
            File.WriteAllText(Paths.Safe(local, Psvr2Toolkit.AppPointer), Path.GetFullPath(folder));
            installClients();
            var existing = Psvr2Toolkit.LoaderInFolder(folder);
            var source = existing ?? Psvr2ClientRuntime.LoaderPath(local);
            var chosen = Psvr2Toolkit.PublishLoader(local, folder, source);
            var bound = Psvr2Toolkit.BindInstalledMods(SteamRoots.Discover(), chosen);
            status(T("Zapisano aplikację PlayStation VR2. Mody biorą loader z " + chosen + " (" + bound + ").",
                "PlayStation VR2 App saved. Mods load " + chosen + " (" + bound + ")."));
            return;
        }
        var loader = Psvr2Toolkit.LoaderInFolder(folder);
        if (loader is null)
        {
            var file = new OpenFileDialog { Title = T("Wskaż psvr2_toolkit_capi_loader.dll", "Select psvr2_toolkit_capi_loader.dll"), Filter = "psvr2_toolkit_capi_loader.dll|psvr2_toolkit_capi_loader.dll|DLL|*.dll" };
            if (file.ShowDialog(Application.Current.MainWindow) != true) return;
            loader = file.FileName;
            if (!Paths.Same(Path.GetFileName(loader), Psvr2Toolkit.LoaderName))
                throw new IOException(T("To nie jest psvr2_toolkit_capi_loader.dll.", "That file is not psvr2_toolkit_capi_loader.dll."));
        }
        installClients();
        var app = Psvr2Toolkit.Inspect(SteamRoots.Discover(), local).AppRoot;
        var path = Psvr2Toolkit.PublishLoader(local, app, loader);
        var writes = Psvr2Toolkit.BindInstalledMods(SteamRoots.Discover(), path);
        status(T("Loader zapisany. Mody biorą go z " + path + " (" + writes + ").", "Loader saved. Mods load it from " + path + " (" + writes + ")."));
    }

    private static async Task<bool> InstallDriver(HttpClient http, string home, bool polish, bool offline, Action<string> status, CancellationToken ct, Window? skiOwner = null)
    {
        string T(string pl, string en) => polish ? pl : en;
        var roots = Psvr2Toolkit.Discover(SteamRoots.Discover()).ToList();
        var remembered = Psvr2Toolkit.Inspect(SteamRoots.Discover(), LocalApp()).AppRoot;
        if (remembered is not null && !roots.Contains(remembered, StringComparer.OrdinalIgnoreCase)) roots.Insert(0, remembered);
        string root;
        if (roots.Count == 1) root = roots[0];
        else
        {
            var dialog = new OpenFolderDialog { Title = T("Wskaż folder PlayStation VR2 App (nie folder gry)", "Select the PlayStation VR2 App folder (not the game folder)") };
            if (dialog.ShowDialog(skiOwner ?? Application.Current.MainWindow) != true) return false;
            root = dialog.FolderName;
        }
        if (!Psvr2Toolkit.IsAppRoot(root))
            throw new IOException(T("Najpierw zainstaluj aplikację PlayStation VR2 ze Steam. Wybrany folder nie zawiera jej sterownika.", "Install the PlayStation VR2 App from Steam first. The selected folder does not contain its driver."));
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            try { RequireIdle(root); break; }
            catch (IOException e) { if (!Ask(polish, e.Message + T("\n\nSpróbować ponownie?", "\n\nTry again?"), skiOwner)) return false; }
        }
        status(T("Weryfikacja dołączonego PSVR2 Toolkit " + Psvr2Toolkit.Version + "…", "Verifying the included PSVR2 Toolkit " + Psvr2Toolkit.Version + "…"));
        var archive = await PackageAsync(http, Psvr2Toolkit.Driver, "Trilex.Psvr2.driver.zip", Path.Combine(home, "psvr2-toolkit", "cache"), offline, ct);
        var stage = Paths.Safe(Path.Combine(home, "psvr2-toolkit"), "driver-" + Guid.NewGuid().ToString("N"));
        await Task.Run(() =>
        {
            Psvr2Toolkit.Extract(archive, stage);
            ct.ThrowIfCancellationRequested();
            Psvr2Toolkit.InstallDriver(root, stage, () => RequireIdle(root));
        }, ct);
        if (skiOwner == null) Publish(status, polish);
        else Paths.AtomicBytes(Paths.Safe(LocalApp(), Psvr2Toolkit.AppPointer), System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(root)));
        status(T("PSVR2 Toolkit " + Psvr2Toolkit.Version + " zainstalowany. Oryginalny sterownik Sony zachowany.", "PSVR2 Toolkit " + Psvr2Toolkit.Version + " installed. The original Sony driver was kept."));
        return true;
    }

    private static void Publish(Action<string> status, bool polish)
    {
        var local = LocalApp();
        var source = Psvr2ClientRuntime.LoaderPath(local);
        if (!File.Exists(source)) return;
        var app = Psvr2Toolkit.Inspect(SteamRoots.Discover(), local).AppRoot;
        var chosen = Psvr2Toolkit.PublishLoader(local, app, source);
        var bound = Psvr2Toolkit.BindInstalledMods(SteamRoots.Discover(), chosen);
        status(polish
            ? "Mody biorą PSVR2 Toolkit z " + chosen + ". Zapisane ścieżki: " + bound + "."
            : "Mods load PSVR2 Toolkit from " + chosen + ". Paths written: " + bound + ".");
    }

    private static async Task<string> PrepareCalibration(HttpClient http, string home, bool polish, bool offline, Action<string> status, CancellationToken ct)
    {
        string T(string pl, string en) => polish ? pl : en;
        status(T("Przygotowanie kalibracji oczu (UnitySetup " + Psvr2Toolkit.CalibrationVersion + ")…", "Preparing eye calibration (UnitySetup " + Psvr2Toolkit.CalibrationVersion + ")…"));
        var archive = await PackageAsync(http, Psvr2Toolkit.Calibration, "Trilex.Psvr2.unitysetup.zip", Path.Combine(home, "psvr2-toolkit", "cache"), offline, ct);
        var tools = Paths.Safe(Path.Combine(home, "psvr2-toolkit"), "unitysetup-" + Psvr2Toolkit.CalibrationVersion);
        var exe = Paths.Safe(tools, Psvr2Toolkit.CalibrationExe);
        var stamp = Paths.Safe(tools, "package.sha256");
        if (!File.Exists(exe) || !File.Exists(stamp) || !Paths.Same(File.ReadAllText(stamp).Trim(), Psvr2Toolkit.Calibration.Sha256))
        {
            if (Directory.Exists(tools)) Directory.Delete(tools, true);
            await Task.Run(() => Psvr2Toolkit.Extract(archive, tools), ct);
            File.WriteAllText(stamp, Psvr2Toolkit.Calibration.Sha256);
        }
        if (!File.Exists(exe)) throw new InvalidDataException("Missing PSVR2Toolkit.UnitySetup.exe");
        ct.ThrowIfCancellationRequested();
        return exe;
    }

    private static async Task LaunchCalibration(HttpClient http, string home, bool polish, bool offline, Action<string> status, CancellationToken ct)
    {
        var exe = await PrepareCalibration(http, home, polish, offline, status, ct);
        await StartCalibration(exe, polish, status, ct);
    }

    private static async Task StartCalibration(string exe, bool polish, Action<string> status, CancellationToken ct)
    {
        string T(string pl, string en) => polish ? pl : en;
        var tools = Path.GetDirectoryName(exe)!;
        if (!Running("vrserver"))
        {
            Process.Start(new ProcessStartInfo("steam://rungameid/250820") { UseShellExecute = true });
            status(T("Oczekiwanie na uruchomienie SteamVR…", "Waiting for SteamVR to start…"));
            var timeout = Stopwatch.StartNew();
            while (!Running("vrserver"))
            {
                if (timeout.Elapsed > TimeSpan.FromSeconds(60)) throw new IOException(T("SteamVR nie uruchomił się. Uruchom go ręcznie i ponów kalibrację.", "SteamVR did not start. Start it manually and retry calibration."));
                await Task.Delay(500, ct);
            }
        }
        ct.ThrowIfCancellationRequested();
        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = tools });
        status(T("Uruchomiono kalibrację oczu. W goglach wybierz Eye Tracking / Gaze Calibration. Wynik sprawdź w oknie UnitySetup.",
            "Eye calibration started. In the headset select Eye Tracking / Gaze Calibration. Check the result in the UnitySetup window."));
    }

    internal static async Task<string> PackageAsync(HttpClient http, ToolkitPackage package, string resourceName, string cache, bool offline, CancellationToken ct)
    {
        Directory.CreateDirectory(cache);
        var target = Paths.Safe(cache, package.Sha256 + ".zip");
        if (File.Exists(target) && new FileInfo(target).Length == package.Bytes && Paths.Same(Paths.Hash(target), package.Sha256)) return target;
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
        if (stream is not null)
        {
            var temp = target + "." + Guid.NewGuid().ToString("N") + ".part";
            try
            {
                await using (stream)
                await using (var output = new FileStream(temp, FileMode.CreateNew))
                    await stream.CopyToAsync(output, ct);
                if (new FileInfo(temp).Length != package.Bytes || !Paths.Same(Paths.Hash(temp), package.Sha256))
                    throw new InvalidDataException("Included PSVR2 Toolkit package failed SHA256/size verification.");
                File.Move(temp, target, true);
                return target;
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        if (offline) throw new IOException("Included PSVR2 Toolkit package is missing and offline mode cannot download it. Dołączonej paczki PSVR2 Toolkit brak, a tryb offline nie może jej pobrać.");
        return await Psvr2Toolkit.DownloadAsync(http, package, cache, ct);
    }

    private static string LocalApp() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private static bool Ask(bool polish, string text, Window? owner = null) => MessageBox.Show(owner ?? Application.Current.MainWindow, text, "PSVR2 Toolkit", MessageBoxButton.YesNo,
        MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
