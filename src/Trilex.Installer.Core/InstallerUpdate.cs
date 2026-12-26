using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace Trilex.Installer.Core;

// Release asset installer-update.signed.json: which package replaces the running installer.
public sealed record InstallerUpdateManifest(int SchemaVersion, string Version, string DownloadUrl, long DownloadBytes, string Sha256);

public static class InstallerUpdate
{
    public const string ManifestName = "installer-update.signed.json";
    public const string ExecutableEntry = "TrilexModInstaller.exe";
    public const long MaximumPackageBytes = 1L << 30;
    private const string Repository = "trilex07/TrilexModInstaller";
    // Files that travel beside the EXE in the release ZIP; replaced only where the user already has them.
    private static readonly string[] Sidecars = ["catalog.signed.json", "packages/vr-core.zip", "packages/martha/vr-core.zip", "packages/crisol/vr-core.zip", "packages/killingfloor3/vr-core.zip", "SHA256SUMS.txt", "LICENSE", "THIRD-PARTY-NOTICES.md"];

    public static InstallerUpdateManifest Verify(byte[] envelopeBytes, string pinnedPublicKey, Version current, Version released)
    {
        if (envelopeBytes.Length > 64 * 1024) throw new InvalidDataException("Update manifest too large");
        var envelope = JsonSerializer.Deserialize<SignedEnvelope>(envelopeBytes, Json.Options) ?? throw new InvalidDataException("Empty update manifest");
        if (envelope.Algorithm != "ECDSA-P256-SHA256-P1363") throw new CryptographicException("Unsupported update signature");
        var payload = Convert.FromBase64String(envelope.Payload);
        using var key = ECDsa.Create();
        key.ImportFromPem(pinnedPublicKey);
        if (key.KeySize != 256 || !key.VerifyData(payload, Convert.FromBase64String(envelope.Signature), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            throw new CryptographicException("Update signature does not match pinned publisher");
        var manifest = JsonSerializer.Deserialize<InstallerUpdateManifest>(payload, Json.Options) ?? throw new InvalidDataException("Empty update payload");
        Validate(manifest);
        var version = System.Version.Parse(manifest.Version);
        if (version != released || version <= current) throw new InvalidDataException("Update manifest does not describe a newer release");
        return manifest;
    }

    public static void Validate(InstallerUpdateManifest manifest)
    {
        if (manifest.SchemaVersion != 1 || !System.Version.TryParse(manifest.Version, out _) || !PlanBuilder.ValidHash(manifest.Sha256) ||
            manifest.DownloadBytes <= 0 || manifest.DownloadBytes > MaximumPackageBytes)
            throw new InvalidDataException("Unsupported update manifest");
        CatalogService.ValidateReleaseUrl(new Uri(manifest.DownloadUrl), Repository);
    }

    public static Uri ManifestUrl(string releaseTag) =>
        new($"https://github.com/{Repository}/releases/download/{Uri.EscapeDataString(releaseTag)}/{ManifestName}");

    public static async Task<byte[]> FetchManifestAsync(HttpClient http, string releaseTag, CancellationToken ct)
    {
        using var response = await ReleaseTransport.SendAsync(http, ManifestUrl(releaseTag), 0, ct);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > 64 * 1024) throw new InvalidDataException("Update manifest too large");
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    public static async Task DownloadAsync(HttpClient http, InstallerUpdateManifest manifest, string destination, IProgress<double>? progress, CancellationToken ct)
    {
        using var response = await ReleaseTransport.SendAsync(http, new Uri(manifest.DownloadUrl), 0, ct);
        response.EnsureSuccessStatusCode();
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        await using (var input = await response.Content.ReadAsStreamAsync(ct))
        await using (var output = new FileStream(destination, FileMode.Create))
        {
            var block = new byte[128 * 1024];
            long total = 0;
            int count;
            while ((count = await input.ReadAsync(block, ct)) > 0)
            {
                total += count;
                if (total > manifest.DownloadBytes) throw new InvalidDataException("Update download is larger than published");
                await output.WriteAsync(block.AsMemory(0, count), ct);
                progress?.Report(100.0 * total / manifest.DownloadBytes);
            }
        }
        if (new FileInfo(destination).Length != manifest.DownloadBytes || !Paths.Same(Paths.Hash(destination), manifest.Sha256))
            throw new InvalidDataException("Update download failed SHA256/size verification");
    }

    // Windows allows renaming a running EXE, so each file is moved aside and the new one takes its name.
    // Any failure puts every original back.
    public static void Apply(string package, string executable)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(executable))!;
        using var zip = ZipFile.OpenRead(package);
        var targets = new List<(ZipArchiveEntry Entry, string Target)>();
        foreach (var name in Sidecars)
        {
            var target = Path.Combine(directory, name.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(target) && zip.GetEntry(name) is { } entry) targets.Add((entry, target));
        }
        targets.Add((zip.GetEntry(ExecutableEntry) ?? throw new InvalidDataException("Update package has no installer"), Path.GetFullPath(executable)));
        var swapped = new List<string>();
        try
        {
            foreach (var (entry, target) in targets) entry.ExtractToFile(target + ".new", true);
            foreach (var (_, target) in targets)
            {
                File.Move(target, target + ".old", true);
                swapped.Add(target);
                File.Move(target + ".new", target);
            }
        }
        catch
        {
            foreach (var target in swapped) File.Move(target + ".old", target, true);
            throw;
        }
        finally
        {
            foreach (var (_, target) in targets) TryDelete(target + ".new");
        }
    }

    // Removes what a previous update moved aside. A file still in use stays for the next start.
    public static void Cleanup(string executable)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(executable))!;
        TryDelete(Path.GetFullPath(executable) + ".old");
        foreach (var name in Sidecars) TryDelete(Path.Combine(directory, name.Replace('/', Path.DirectorySeparatorChar)) + ".old");
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
