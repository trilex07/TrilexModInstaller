using System.IO.Compression;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

internal sealed record ManualKit(string GameId, bool Full);

public sealed partial class InstallerViewModel
{
    private readonly bool portableKit;
    private byte[] catalogEnvelope;
    internal IEnumerable<GameManifest> ReleasedGames => catalog.Games.Where(g => (g.State is "stable" or "preview") && AdapterFor(g.Id) != null);
    internal string GameName => Game.Name;
    internal string GameId => gameId;
    internal bool HasFullPackage => gameId == "darkness2" || Game.Modules.Any(m => FullExtra(m));
    private static bool FullExtra(ModuleManifest m) => m.State == "stable" && !m.Required && m.Id is not ("polish-text" or "polish-dubbing");

    internal void SelectPackage(bool full)
    {
        TextLanguage = "en";
        VoiceLanguage = "en";
        HdTextures = full && gameId == "darkness2";
        foreach (var module in Modules.Where(m => m.Selectable))
            module.Selected = full && FullExtra(module.Manifest);
    }

    internal bool RestoreGuidedChoices()
    {
        var installed = SafeReceipt(GameRoot);
        if (installed?.GameId != GameId) return false;
        var selected = installed.Choices.SelectedModules.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var module in Modules.Where(m => m.Selectable))
            module.Selected = selected.Contains(module.Manifest.Id);
        TextLanguage = installed.Choices.TextLanguage;
        VoiceLanguage = installed.Choices.VoiceLanguage;
        HdTextures = GameId == "darkness2" && selected.Contains("hd-textures");
        return true;
    }

    [UnconditionalSuppressMessage("SingleFile", "IL3000", Justification="An empty Assembly.Location identifies the bundled release needed for an offline kit.")]
    internal async Task SaveManualZip(string destination, bool full, CancellationToken ct)
    {
        if (catalog.ExpiresUtc <= DateTimeOffset.UtcNow) throw new InvalidDataException("Update the signed catalog before downloading.");
        if (full && !HasFullPackage) throw new InvalidOperationException("This game has only a Basic VR package.");
        if (!string.IsNullOrEmpty(typeof(App).Assembly.Location))
            throw new InvalidOperationException("Use the self-contained release executable to create a portable ZIP.");
        var exe = Environment.ProcessPath ?? throw new IOException("Installer executable missing.");
        var downloader = new PackageDownloader(http, Path.Combine(Home, "cache"));
        var progress = BeginInstallProgress(catalog.Version);
        Activity = "Preparing the offline ZIP…";
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".partial";
        var texture = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            var candidates = Game.Modules.Concat(Game.BuildProfiles?.SelectMany(p => p.Modules) ?? []);
            var selected = candidates.Where(m => m.Required || (full && FullExtra(m)) ||
                (gameId == "darkness2" && m.Id == "darkness-menu")).ToList();
            var ids = selected.Select(m => m.Id).ToHashSet();
            // Include transitive dependencies for both the default and alternate executable profiles.
            for (int previous = -1; previous != ids.Count;)
            {
                previous = ids.Count;
                foreach (var dep in candidates.Where(m => ids.Contains(m.Id)).SelectMany(m => m.Dependencies)) ids.Add(dep);
            }
            selected = candidates.Where(m => ids.Contains(m.Id)).DistinctBy(m => (m.Id,m.ArchiveSha256)).ToList();
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                async Task Add(string file, string name)
                {
                    ct.ThrowIfCancellationRequested();
                    using var input = File.OpenRead(file);
                    using var output = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
                    await input.CopyToAsync(output, ct);
                }
                void Bytes(string name, byte[] data)
                {
                    using var target = zip.CreateEntry(name).Open();
                    target.Write(data);
                }
                await Add(exe,"Prepare Manual Files.exe");
                foreach (var name in new[]{"LICENSE","THIRD-PARTY-NOTICES.md"})
                {
                    using var notice=typeof(App).Assembly.GetManifestResourceStream("Trilex.Notices."+name) ?? throw new IOException("Missing notice "+name);
                    using var entry=zip.CreateEntry(name).Open();
                    await notice.CopyToAsync(entry,ct);
                }
                Bytes("catalog.signed.json",catalogEnvelope);
                Bytes("manual-kit.json",System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new ManualKit(gameId,full),Json.Options));
                Bytes("README.txt",Encoding.UTF8.GetBytes($"Extract the entire ZIP. Run Prepare Manual Files.exe on the PC with {Game.Name}. Choose your game folder and a separate output folder. Copy the contents of the generated files folder into your game folder. Read README-EN.md in the output before copying. Preparation runs offline and uses your own game assets."));
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var module in selected)
                {
                    if (module.State != "stable" || !PlanBuilder.HasDistributionReview(module))
                        throw new InvalidDataException("Unavailable package: " + module.Id);
                    var folder = IsSingularity ? "packages/" : $"packages/{gameId}/";
                    var name = folder + (HasStoreProfiles || IsWonderlands ? module.ArchiveSha256!.ToUpperInvariant() : module.Id) + ".zip";
                    if (!names.Add(name)) continue;
                    WorkDetail = module.Label("en");
                    var file = BundleSource.ArchiveAt(AppContext.BaseDirectory,module,gameId,Log)
                        ?? await downloader.GetAsync(module,offline,progress,ct);
                    await Add(file,name);
                }
                if (LocalExtractorTools.Required(selected))
                {
                    await LocalExtractorTools.EnsureAsync(http,offline,progress,ct);
                    var folder = Path.GetDirectoryName(LocalExtractorTools.Resolve())!;
                    foreach (var name in LocalExtractorTools.Files.Keys.Concat(["LICENSE.txt","readme.txt"]))
                        await Add(Path.Combine(folder,name),"tools/ueviewer/"+name);
                }
                if (LocalAudioTools.Required(selected))
                {
                    await LocalAudioTools.EnsureAsync(http,offline,progress,ct);
                    var encoder=LocalAudioTools.Resolve();
                    await Add(encoder,"tools/audio/ffmpeg.exe");
                    foreach (var name in new[]{"LICENSE","README.txt","SOURCE.txt"})
                        await Add(Path.Combine(Path.GetDirectoryName(encoder)!,name),"tools/audio/"+name);
                }
                if (gameId=="darkness2" && full)
                {
                    if(offline)throw new IOException("Downloading the Darkness II HD texture source requires internet.");
                    await new DarknessTextureDownload(http).SaveAsync(texture,progress,ct);
                    await Add(texture,"tools/"+DarknessTextureDownload.FileName);
                }
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temporary,destination,true);
            Activity = "ZIP saved to " + destination;
            Percent = 100;
        }
        finally
        {
            File.Delete(temporary);
            File.Delete(texture);
        }
    }
}
