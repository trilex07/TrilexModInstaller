using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

public partial class SkiWindow : Window
{
    private readonly Localization labels = new();
    private readonly string preference;
    private readonly string home;
    private readonly bool offline;
    private bool useLocalZip;
    private string parent = SkiJumpingTx.DefaultParent;
    private CancellationTokenSource? operation;

    private readonly Action<string> saveLanguage;
    internal SkiWindow(string home, string language, bool offline, Action<string>? onLanguageChanged = null)
    {
        InitializeComponent();
        this.offline = offline;
        this.home = home;
        saveLanguage = onLanguageChanged ?? (value => InstallerLanguage.Save(home, value));
        preference = Path.Combine(home, "ski-jumping-tx-folder.txt");
        DataContext = labels;
        Release.Text = "v" + SkiJumpingTx.Version;
        try
        {
            if (File.Exists(preference))
            {
                var saved = File.ReadAllText(preference).Trim();
                if (Path.IsPathFullyQualified(saved) && Directory.Exists(saved)) parent = saved;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var promptsFile = Path.Combine(home, "ski-jumping-tx-prompts.txt");
        Prompts.SelectedItem = Auto;
        try
        {
            if (File.Exists(promptsFile))
                Prompts.SelectedItem = File.ReadAllText(promptsFile).Trim() switch
                {
                    nameof(SkiJumpingTx.VrPrompts.Sense) => Sense,
                    nameof(SkiJumpingTx.VrPrompts.Touch) => Touch,
                    _ => Auto
                };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Prompts.SelectionChanged += (_, _) =>
        {
            try { File.WriteAllText(promptsFile, SelectedPrompts.ToString()); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { Status.Text = labels["SkiPromptsSaveError"]; }
        };
        SetLanguage(language);
        Closing += (_, e) =>
        {
            if (operation == null) return;
            e.Cancel = true;
            CancelInstall();
        };
    }

    private void SetLanguage(string language)
    {
        labels.Set(language);
        LanguageSwitch.Content = language == "pl" ? "English" : "Polski";
        RefreshPanel();
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        SetLanguage(labels.Language == "pl" ? "en" : "pl");
        try { saveLanguage(labels.Language); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { Status.Text = labels.Language == "pl" ? "Nie udało się zapisać języka." : "Could not save your language choice."; }
    }

    private void RefreshPanel()
    {
        Destination.Text = SkiJumpingTx.InstallPath(parent);
        bool installed = SkiJumpingTx.IsInstalled(parent);
        useLocalZip = SkiJumpingTx.LocalPackageAvailable;
        Install.Content = labels[useLocalZip ? "SkiFromZip" : "Download"];
        Play.Visibility = installed ? Visibility.Visible : Visibility.Collapsed;
        Shortcut.Visibility = Install.Visibility = installed ? Visibility.Collapsed : Visibility.Visible;
        if (!installed && (File.Exists(Destination.Text) || Directory.Exists(Destination.Text)))
        {
            Install.IsEnabled = false;
            Status.Text = labels["SkiOccupied"];
            return;
        }
        Install.IsEnabled = !installed && (!offline || useLocalZip);
        Status.Text = labels[installed ? "SkiInstalled" : Install.IsEnabled ? "SkiFolder" : "SkiOffline"];
    }

    private void RememberFolder() => File.WriteAllText(preference, parent);

    private void Browse_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        var dialog = new OpenFolderDialog { Title = labels["SkiFolder"] };
        if (Directory.Exists(parent)) dialog.InitialDirectory = parent;
        if (dialog.ShowDialog(this) != true) return;
        var chosen = dialog.FolderName;
        // A user locating an existing copy may pick the game directory itself.
        var outer = Directory.GetParent(chosen);
        parent = outer != null && string.Equals(SkiJumpingTx.InstallPath(outer.FullName),
            Path.TrimEndingDirectorySeparator(chosen), StringComparison.OrdinalIgnoreCase) ? outer.FullName : chosen;
        RefreshPanel();
        if (Play.Visibility == Visibility.Visible) RememberFolder();
    });

    private void SetBusy(bool busy)
    {
        Toolkit.IsEnabled = Play.IsEnabled = Shortcut.IsEnabled = Browse.IsEnabled = LanguageSwitch.IsEnabled = !busy;
        Meter.Visibility = Stop.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Stop.IsEnabled = busy;
        if (busy)
        {
            Install.Visibility = Visibility.Collapsed;
            Meter.IsIndeterminate = true;
            Status.Text = labels[useLocalZip ? "SkiCheckingZip" : "SkiDownload"] + "…";
        }
    }

    private void Report(SkiJumpingProgress progress)
    {
        var stage = labels[progress.Stage switch
        {
            "extract" => "SkiExtract",
            "local" => "SkiCheckingZip",
            _ => "SkiDownload"
        }];
        if (progress.Radio) stage = "TX Radio · " + stage;
        var mb = progress.Completed / 1048576d;
        Meter.IsIndeterminate = progress.Total <= 0;
        if (progress.Total <= 0) { Status.Text = $"{stage}   {mb:N1} MiB"; return; }
        Meter.Value = Math.Clamp(100d * progress.Completed / progress.Total, 0, 100);
        Status.Text = $"{stage}   {Meter.Value:N0}%   ·   {mb:N1} / {progress.Total / 1048576d:N1} MiB";
    }

    private async Task<string?> CheckRuntimeAsync(CancellationToken token)
    {
        const string title = "Ski Jumping TX · Microsoft Visual C++ x64";
        SkiVisualCpp.Stage? stage = null;
        string message;
        try
        {
            var result = await SkiVisualCpp.EnsureAsync(offline,
                () => MessageBox.Show(this, labels["SkiVcAsk"] + "\n\n" + WindowsPrerequisites.VisualCppX64Url,
                    title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes,
                current =>
                {
                    stage = current;
                    Status.Text = labels["SkiVc" + current];
                    Stop.IsEnabled = current != SkiVisualCpp.Stage.Install;
                }, token);
            if (result.Status == SkiVisualCpp.Result.Ready) return null;
            if (result.Status == SkiVisualCpp.Result.Declined) return labels["SkiCancelled"];
            message = labels["SkiVc" + result.Status];
            if (result.Status == SkiVisualCpp.Result.Failed) message += " " + result.ExitCode;
            if (result.Status == SkiVisualCpp.Result.Offline) message += "\n" + WindowsPrerequisites.VisualCppX64Url;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            message = labels[stage switch
            {
                SkiVisualCpp.Stage.Download => "SkiVcDownloadError",
                SkiVisualCpp.Stage.Verify => "SkiVcInvalidPackage",
                SkiVisualCpp.Stage.Install => "SkiVcInstallError",
                _ => "SkiVcMissing"
            }] + "\n" + ex.Message;
        }
        MessageBox.Show(this, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        return message.Split('\n')[0];
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        if (operation != null || !Install.IsEnabled) return;
        if (useLocalZip && !SkiJumpingTx.LocalPackageAvailable)
        {
            RefreshPanel();
            Status.Text = labels["SkiMissingZip"];
            return;
        }
        using var request = new CancellationTokenSource();
        operation = request;
        SetBusy(true);
        var progress = new Progress<SkiJumpingProgress>(value =>
        {
            if (operation == request && !request.IsCancellationRequested) Report(value);
        });
        string? failure = null;
        try
        {
            failure = await CheckRuntimeAsync(request.Token);
            if (failure != null) return;
            request.Token.ThrowIfCancellationRequested();
            SetBusy(true);
            await SkiJumpingTx.InstallAsync(parent, progress, request.Token, localOnly: offline || useLocalZip);
            if (Shortcut.IsChecked == true)
            {
                try { SkiJumpingTx.CreateDesktopShortcut(parent); }
                catch (Exception ex) { failure = labels["SkiShortcutFailure"] + ex.Message; }
            }
            RememberFolder();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { failure = labels["SkiCancelled"]; }
        catch (Exception ex) { failure = labels["SkiError"] + ex.Message; }
        finally
        {
            operation = null;
            SetBusy(false);
            RefreshPanel();
            if (failure != null) Status.Text = failure;
        }
    }

    private async void Toolkit_Click(object sender, RoutedEventArgs e)
    {
        if (operation != null) return;
        using var request = new CancellationTokenSource();
        operation = request;
        SetBusy(true);
        var message = "";
        Status.Text = "PS VR2 Toolkit…";
        try
        {
            await Psvr2ToolkitSetup.ConfigureSki(this, home, labels.Language == "pl", offline, sender == Calibrate,
                value => Status.Text = message = value, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { message = labels["SkiToolkitCancel"]; }
        catch (Exception ex) { message = labels["SkiError"] + ex.Message; }
        finally
        {
            operation = null;
            SetBusy(false);
            RefreshPanel();
            if (message.Length > 0) Status.Text = message;
        }
    }

    private void CancelInstall()
    {
        Stop.IsEnabled = false;
        Status.Text = labels["SkiCancel"];
        operation?.Cancel();
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => CancelInstall();
    private void PC_Click(object sender, RoutedEventArgs e) => Run(() => SkiJumpingTx.Launch(parent, false));
    private SkiJumpingTx.VrPrompts SelectedPrompts =>
        Prompts.SelectedItem == Sense ? SkiJumpingTx.VrPrompts.Sense :
        Prompts.SelectedItem == Touch ? SkiJumpingTx.VrPrompts.Touch : SkiJumpingTx.VrPrompts.Auto;

    private void VR_Click(object sender, RoutedEventArgs e) => Run(() => SkiJumpingTx.Launch(parent, true, SelectedPrompts));
    private void Open_Click(object sender, RoutedEventArgs e) => Run(() =>
        Process.Start(new ProcessStartInfo(SkiJumpingTx.InstallPath(parent)) { UseShellExecute = true }));
    private void Shortcut_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        SkiJumpingTx.CreateDesktopShortcut(parent);
        Status.Text = labels["SkiCreated"];
    });

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) { Status.Text = labels["SkiError"] + ex.Message; }
    }

    internal static void Smoke(string output)
    {
        Directory.CreateDirectory(output);
        Environment.SetEnvironmentVariable("TRILEX_HOME", Path.GetFullPath(output));
        Psvr2ToolkitSetup.VerifySkiResources();
        var panel = new SkiWindow(output, InstallerLanguage.Load(output), false);
        try
        {
            var initial = panel.labels.Language;
            panel.Language_Click(panel, new RoutedEventArgs());
            if (panel.labels.Language == initial || InstallerLanguage.Load(output) != panel.labels.Language)
                throw new InvalidDataException("Installer language switch failed.");
            panel.Language_Click(panel, new RoutedEventArgs());
            panel.parent = Path.GetFullPath(output);
            void Render(string name, Window? window = null, int width = 710, int height = 590)
            {
                var root = (FrameworkElement)(window ?? panel).Content;
                panel.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                root.Measure(new Size(width, height));
                root.Arrange(new Rect(0, 0, width, height));
                root.UpdateLayout();
                if (panel.Cover.Source is not BitmapSource { PixelWidth: > 0 })
                    throw new InvalidDataException("Game artwork unavailable.");
                var bitmap = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                bitmap.Render(root);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create(Path.Combine(output, name + ".png"));
                encoder.Save(file);
            }
#if !SKI_ONLY
            var guided = new GuidedWindow();
            var advanced = new MainWindow(((InstallerViewModel)guided.DataContext).GameId);
            try
            {
                var model = (InstallerViewModel)guided.DataContext;
                if (model.UiLanguage != initial || ((InstallerViewModel)advanced.DataContext).UiLanguage != initial)
                    throw new InvalidDataException("Inconsistent installer languages.");
                Render("ski-library", guided, 1100, 710);
                foreach (var lang in new[] {"pl", "en", initial})
                {
                    guided.LanguagePicker.SelectedValue = lang;
                    Render("ski-library-" + lang, guided, 1100, 710);
                    if (model.UiLanguage != lang || InstallerLanguage.Load(output) != lang)
                        throw new InvalidDataException("Guided language switch failed.");
                }
                Render("ski-advanced", advanced, 1024, 740);
                foreach (var card in new[] { guided.SkiCard, advanced.SkiCard })
                    if (card.Visibility != Visibility.Visible || !card.IsEnabled || card.ActualWidth <= 0)
                        throw new InvalidDataException("Game entry missing or inaccessible.");
            }
            finally { advanced.Close(); guided.Close(); }
#endif
            foreach (var language in new[] { "en", "pl" })
            {
                panel.SetLanguage(language);
                foreach (var key in new[] { "Ask", "Offline", "Download", "Verify", "Install", "InvalidPackage",
                    "UacCancelled", "Restart", "Missing", "Failed", "DownloadError", "InstallError" })
                    if (panel.labels["SkiVc" + key] == "SkiVc" + key)
                        throw new InvalidDataException("Missing runtime message: " + key);
                Render("ski-" + language);
                if (panel.InstallToolkit.Content?.ToString() != panel.labels["SkiToolkit"] ||
                    panel.Calibrate.Content?.ToString() != panel.labels["SkiCalibrate"] ||
                    !panel.Toolkit.IsEnabled || panel.Toolkit.ActualHeight <= 0)
                    throw new InvalidDataException("PS VR2 actions missing.");
                if (panel.Shortcut.IsChecked != true || panel.Shortcut.Content?.ToString() != panel.labels["SkiShortcut"] ||
                    panel.Install.Content?.ToString() != panel.labels[SkiJumpingTx.LocalPackageAvailable ? "SkiFromZip" : "Download"] || !panel.Install.IsEnabled ||
                    panel.Play.Visibility != Visibility.Collapsed) throw new InvalidDataException("Invalid install panel.");
            }
            var offlinePanel = new SkiWindow(output, "pl", true);
            try
            {
                offlinePanel.parent = panel.parent;
                offlinePanel.RefreshPanel();
                if (offlinePanel.Install.IsEnabled != SkiJumpingTx.LocalPackageAvailable)
                    throw new InvalidDataException("Offline install requires an adjacent ZIP.");
            }
            finally { offlinePanel.Close(); }
            // Layout fixture only. No installation, shortcut or process launch.
            foreach (var language in new[] { "en", "pl" })
            {
                panel.SetLanguage(language);
                panel.Play.Visibility = Visibility.Visible;
                panel.Install.Visibility = panel.Shortcut.Visibility = Visibility.Collapsed;
                panel.Status.Text = panel.labels["SkiInstalled"];
                Render("ski-play-" + language);
                if (panel.Prompts.Items.Count != 3 || panel.Prompts.SelectedIndex < 0 || panel.Prompts.ActualWidth <= 0)
                    throw new InvalidDataException("VR button prompts selector missing.");
            }
            panel.RefreshPanel();
            panel.Shortcut.IsChecked = false;
            panel.SetBusy(true);
            panel.Report(new SkiJumpingProgress(SkiJumpingTx.LocalPackageAvailable ? "local" : "download", 1048576, 4194304));
            Render("ski-progress");
            if (panel.Toolkit.IsEnabled || panel.Shortcut.IsEnabled || panel.Meter.Value != 25 || !panel.Stop.IsEnabled || panel.Browse.IsEnabled)
                throw new InvalidDataException("Invalid progress panel.");
            panel.SetBusy(false);
            panel.parent = Path.GetFullPath(output);
            panel.RefreshPanel();
            if (panel.Shortcut.IsChecked != false || !panel.Shortcut.IsEnabled || !panel.Install.IsEnabled || !panel.Browse.IsEnabled || panel.Meter.Visibility != Visibility.Collapsed)
                throw new InvalidDataException("Install controls did not reset.");
        }
        finally { panel.Close(); }
    }
}
