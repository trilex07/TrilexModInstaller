global using System.IO;
global using System.Net.Http;
using Trilex.Installer.Core;
using System.Windows;
using Trilex.Installer.Desktop;

namespace Trilex.SkiJumping.Setup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--ski-smoke", var output])
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            try
            {
                var resources = typeof(Installer.Core.SkiJumpingTx).Assembly.GetManifestResourceNames();
                if (resources.Any(name => name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("A conversion tool is embedded in the game installer.");
                SkiWindow.Smoke(output);
                Shutdown(0);
            }
            catch (Exception ex)
            {
                File.WriteAllText(output + ".failure.txt", ex.ToString());
                Shutdown(1);
            }
            return;
        }

        try
        {
            var home = Environment.GetEnvironmentVariable("TRILEX_HOME") ??
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Trilex", "ModInstaller");
            Directory.CreateDirectory(home);
            var language = InstallerLanguage.Load(home);
            MainWindow = new SkiWindow(home, language, false) { WindowStartupLocation = WindowStartupLocation.CenterScreen };
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ski Jumping TX", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
