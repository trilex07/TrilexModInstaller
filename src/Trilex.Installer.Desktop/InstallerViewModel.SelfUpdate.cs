using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

public sealed partial class InstallerViewModel
{
    private string updateStatus = "";
    private Version? availableUpdate;
    public string InstallerVersionLabel => "v" + InstallerVersionText;
    public string UpdateStatus { get => updateStatus; private set { updateStatus = value; Changed(); } }
    public string UpdateButtonLabel => L[availableUpdate is null ? "UpdatesCheck" : "GuidedUpdate"];
    internal Version? AvailableUpdate => availableUpdate;
    internal bool UpdateApplied { get; private set; }

    // One check for both: the mod list and the release tag of the installer are read together.
    internal async Task CheckForUpdates(CancellationToken ct, int seconds = 20)
    {
        UpdateStatus = L["UpdatesChecking"];
        try { await RefreshGuidedLibrary(ct, seconds); }
        finally { RefreshUpdateStatus(); }
    }

    internal void RefreshUpdateStatus()
    {
        var latest = CatalogService.ParseReleaseVersion(catalogs.LatestReleaseTag);
        availableUpdate = latest is not null && latest > InstallerVersion ? latest : null;
        var mods = OutdatedMods();
        UpdateStatus =
            latest is null ? L["UpdatesUnknown"] :
            availableUpdate is not null ? string.Format(L["UpdatesInstaller"], availableUpdate.ToString(3)) :
            !modListRead ? L["UpdatesNoModList"] :
            mods.Count == 0 ? L["UpdatesNone"] :
            string.Format(L[mods.Count == 1 ? "UpdatesMod" : "UpdatesMods"], mods.Count == 1 ? mods[0] : mods.Count);
        installerUpdatePage = catalogs.LatestReleasePage;
        Changed(nameof(UpdateButtonLabel));
    }

    // Downloads the signed package of the latest release and puts it in place of this EXE.
    internal async Task SelfUpdate(string executable, CancellationToken ct)
    {
        if (availableUpdate is null || catalogs.LatestReleaseTag is not { } tag) return;
        var package = Path.Combine(Home, "update", "TrilexModInstaller-" + availableUpdate.ToString(3) + ".zip");
        try
        {
            Activity = (ui=="pl"?"Pobieranie instalatora ":"Downloading installer ") + availableUpdate.ToString(3) + "…";
            var envelope = await InstallerUpdate.FetchManifestAsync(http, tag, ct);
            var manifest = InstallerUpdate.Verify(envelope, PublisherKey(), InstallerVersion, availableUpdate);
            await InstallerUpdate.DownloadAsync(http, manifest, package, new Progress<double>(p => Percent = p), ct);
            InstallerUpdate.Apply(package, executable);
            UpdateApplied = true;
            Activity = ui=="pl"?"Zaktualizowano instalator. Ponowne uruchamianie…":"Installer updated. Restarting…";
            Log("Installer updated to " + manifest.Version);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or UnauthorizedAccessException or InvalidDataException or CryptographicException or JsonException)
        {
            Log("Installer update failed: " + e.Message);
            throw new InvalidOperationException((ui=="pl"?"Aktualizacja nie powiodła się. Pobierz instalator ze strony wydania. ":"Update failed, the installer was not changed. Download it from the release page instead. ") + e.Message, e);
        }
        finally
        {
            if (File.Exists(package)) File.Delete(package);
        }
    }

    private static string PublisherKey()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames().Single(x => x.EndsWith("trusted-publisher.pem", StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
}
