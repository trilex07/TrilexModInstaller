using System.Security.Cryptography;
using System.Windows;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

internal static partial class Psvr2ToolkitSetup
{
    private const string LoaderSha = "30A456CC81C2B0D687FE987C2988EE90DCCB54AC24F52C4AAAF8F79AF7BC82D8";
    private const string CalibrationExeSha = "EAD801447B5CA90778F6CF2F35AAB805BCBC57F404523399430CDB8474015A02";

    private static Stream SkiResource(string name) =>
        typeof(Psvr2ToolkitSetup).Assembly.GetManifestResourceStream("Trilex.Psvr2." + name)
            ?? throw new InvalidDataException("Missing PS VR2 Toolkit resource: " + name);

    // Smoke fixture only: the files are hashed there, never loaded.
    internal static void ExtractSkiDriver(string folder) => System.IO.Compression.ZipFile.ExtractToDirectory(SkiResource("driver.zip"), folder, true);

    // Check release payloads in memory only. Never invoke SteamVR, the driver installer or UnitySetup in smoke.
    internal static void VerifySkiResources()
    {
        foreach (var (name, sha, length) in new[]
        {
            (Psvr2Toolkit.LoaderName, LoaderSha, 427520L),
            ("driver.zip", Psvr2Toolkit.Driver.Sha256, Psvr2Toolkit.Driver.Bytes),
            ("unitysetup.zip", Psvr2Toolkit.Calibration.Sha256, Psvr2Toolkit.Calibration.Bytes)
        })
        {
            using var stream = SkiResource(name);
            if (stream.Length != length || !Paths.Same(Convert.ToHexString(SHA256.HashData(stream)), sha))
                throw new InvalidDataException("Invalid PS VR2 Toolkit resource: " + name);
        }
    }

    private const string LoaderNotice = """
PSVR2 Toolkit CAPI loader. Copyright (c) 2026 Bnuuy Solutions, MIT.
https://github.com/BnuuySolutions/PSVR2Toolkit

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:
The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.
THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
""";

    private static void InstallSkiLoader(string home)
    {
        using var stream = SkiResource(Psvr2Toolkit.LoaderName);
        using var data = new MemoryStream();
        stream.CopyTo(data);
        var bytes = data.ToArray();
        if (!Paths.Same(Convert.ToHexString(SHA256.HashData(bytes)), LoaderSha))
            throw new InvalidDataException("PS VR2 CAPI loader SHA-256 mismatch.");
        var file = Paths.Safe(Path.Combine(home, "psvr2-toolkit", "cache"), LoaderSha + ".dll");
        Paths.AtomicBytes(file, bytes);
        // Keep this installation independent of the mod bridges and other games' INI files.
        Paths.AtomicBytes(Paths.Safe(LocalApp(), "Trilex/PSVR2Toolkit/capi/LICENSE-PSVR2Toolkit.txt"),
            System.Text.Encoding.UTF8.GetBytes(LoaderNotice));
        var installed = Psvr2Toolkit.PublishLoader(LocalApp(), null, file);
        if (!Paths.Same(Paths.Hash(installed), LoaderSha)) throw new IOException("PS VR2 CAPI loader verification failed.");
    }

    internal static async Task ConfigureSki(Window owner, string home, bool polish, bool offline,
        bool calibrate, Action<string> status, CancellationToken ct)
    {
        string T(string pl, string en) => polish ? pl : en;
        if (Running("PSVR2Toolkit.UnitySetup"))
            throw new IOException(T("Kalibracja jest już otwarta. Zamknij UnitySetup i spróbuj ponownie.",
                "Calibration is already open. Close UnitySetup and try again."));
        var sight = Psvr2Toolkit.Inspect(SteamRoots.Discover(), LocalApp());
        bool install = !sight.DriverInstalled || !calibrate;
        if (install && !Ask(polish, T(
            $"Zainstalować PS VR2 Toolkit {Psvr2Toolkit.Version} i narzędzie do kalibracji wzroku?\n\nTo eksperymentalny sterownik dla aplikacji PlayStation VR2. Zamknij grę, SteamVR i aplikację PlayStation VR2. Instalator zachowa oryginalny sterownik Sony.\n\ngithub.com/BnuuySolutions/PSVR2Toolkit",
            $"Install PS VR2 Toolkit {Psvr2Toolkit.Version} and the eye calibration tool?\n\nThis experimental driver works with the PlayStation VR2 App. Close the game, SteamVR and the PlayStation VR2 App. Setup will keep the original Sony driver.\n\ngithub.com/BnuuySolutions/PSVR2Toolkit"), owner)) return;

        if (Running("Skoki-Win64-Shipping") || Running("Skoki"))
            throw new IOException(T("Zamknij Ski Jumping TX i spróbuj ponownie.", "Close Ski Jumping TX and try again."));
        using var http = CatalogService.CreateHttpClient();
        if (install && !await InstallDriver(http, home, polish, offline, status, ct, owner)) return;
        ct.ThrowIfCancellationRequested();
        if (install || (!Paths.Same(Paths.HashOrNull(Psvr2ClientRuntime.LoaderPath(LocalApp())), LoaderSha)
            && Ask(polish, T(
                "Sterownik jest już zainstalowany. Dodać dołączoną bibliotekę do obsługi PS VR2 w grze? Wybierz „Nie”, aby przejść do samej kalibracji.",
                "The driver is installed. Set up the included PS VR2 client for the game? Choose No to continue with calibration only."), owner)))
            InstallSkiLoader(home);
        var exe = await PrepareCalibration(http, home, polish, offline, status, ct);
        if (!Paths.Same(Paths.Hash(exe), CalibrationExeSha))
            throw new InvalidDataException("PSVR2Toolkit.UnitySetup.exe SHA-256 mismatch.");
        if (!calibrate)
        {
            status(T("PS VR2 Toolkit i narzędzie do kalibracji są gotowe.", "PS VR2 Toolkit and the calibration tool are ready."));
            if (!Ask(polish, T("Uruchomić SteamVR i kalibrację wzroku teraz?", "Start SteamVR and eye calibration now?"), owner)) return;
        }
        ct.ThrowIfCancellationRequested();
        await StartCalibration(exe, polish, status, ct);
    }
}
