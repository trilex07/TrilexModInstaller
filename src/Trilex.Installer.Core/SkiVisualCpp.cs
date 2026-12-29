using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace Trilex.Installer.Core;

// Only the two Ski Jumping TX frontends use this policy. The Unreal x64 binary
// imports all three libraries and is built with MSVC 14.50.35717.
public static class SkiVisualCpp
{
    public enum Result { Ready, Declined, Offline, InvalidPackage, UacCancelled, Restart, Missing, Failed }
    public enum Stage { Download, Verify, Install }
    public sealed record Outcome(Result Status, int ExitCode = 0);
    internal static readonly Version Minimum = new(14, 50, 35717, 0);
    internal const string Arguments = "/install /passive /norestart";

    public static bool Present() => OperatingSystem.IsWindows() && Environment.Is64BitOperatingSystem &&
        Inspect(Environment.GetFolderPath(Environment.SpecialFolder.System));

    internal static bool Inspect(string folder) => WindowsPrerequisites.InspectSkiDirectory(folder).Present;
    private static bool Recent(FileVersionInfo info) =>
        new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart) >= Minimum;

    public static Task<Outcome> EnsureAsync(bool offline, Func<bool> ask, Action<Stage> report, CancellationToken token) =>
        CheckAsync(offline, ask, report, Present, DownloadAsync, path => TrustedPackage(path), InstallAsync, token);

    internal static async Task<Outcome> CheckAsync(bool offline, Func<bool> ask, Action<Stage> report,
        Func<bool> present, Func<string,CancellationToken,Task> download, Func<string,bool> verify,
        Func<string,Task<int>> install, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (present()) return new(Result.Ready);
        if (offline) return new(Result.Offline);
        if (!ask()) return new(Result.Declined);
        token.ThrowIfCancellationRequested();

        var dir = Directory.CreateTempSubdirectory("Trilex-Ski-VC-");
        var path = Path.Combine(dir.FullName, "vc_redist.x64.exe");
        try
        {
            report(Stage.Download);
            await download(path, token);
            token.ThrowIfCancellationRequested();
            report(Stage.Verify);
            // Do not allow replacement between signature verification and UAC.
            using var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!await Task.Run(() => verify(path), token)) return new(Result.InvalidPackage);
            token.ThrowIfCancellationRequested();
            report(Stage.Install);
            int code;
            try { code = await install(path); }
            catch (Win32Exception e) when (e.NativeErrorCode == 1223) { return new(Result.UacCancelled); }
            if (code is 1602 or 1223) return new(Result.UacCancelled, code);
            if (code is 3010 or 1641) return new(Result.Restart, code);
            if (code is not (0 or 1638)) return new(Result.Failed, code);
            return new(present() ? Result.Ready : Result.Missing, code);
        }
        finally
        {
            try { File.Delete(path); dir.Delete(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }

    private static async Task DownloadAsync(string path, CancellationToken token)
    {
        using var client = new HttpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        using var response = await client.GetAsync(WindowsPrerequisites.VisualCppX64Url,
            HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("HTTPS");
        await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        byte[] buffer = new byte[81920];
        int n;
        while ((n = await input.ReadAsync(buffer, timeout.Token)) > 0)
        {
            if (output.Length + n > 128L * 1024 * 1024) throw new InvalidDataException("VC++ > 128 MiB");
            await output.WriteAsync(buffer.AsMemory(0, n), timeout.Token);
        }
        if (response.Content.Headers.ContentLength is long length && output.Length != length)
            throw new EndOfStreamException();
    }

    private static async Task<int> InstallAsync(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path, Arguments)
        {
            UseShellExecute = true, Verb = "runas", WorkingDirectory = Environment.SystemDirectory
        }) ?? throw new InvalidOperationException("vc_redist.x64.exe");
        // Once elevated, let the Microsoft installer finish even if the outer window closes.
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    internal static bool TrustedPackage(string path, bool cacheOnly = false)
    {
        if (!OperatingSystem.IsWindows() || !MicrosoftSignature.Verify(path, cacheOnly)) return false;
        var info = FileVersionInfo.GetVersionInfo(path);
        return string.Equals(info.OriginalFilename, "VC_redist.x64.exe", StringComparison.OrdinalIgnoreCase) &&
            info.ProductName?.Contains("Visual C++", StringComparison.OrdinalIgnoreCase) == true &&
            info.ProductName.Contains("x64", StringComparison.OrdinalIgnoreCase) && Recent(info);
    }

    // Read the signer from the exact policy result that validated the file,
    // rather than choosing an unrelated certificate from a signed container.
    private static class MicrosoftSignature
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct TrustFile { public uint Size; public IntPtr Name, Handle, Subject; }

        [StructLayout(LayoutKind.Sequential)]
        private struct TrustData
        {
            public uint Size;
            public IntPtr Policy, Client;
            public uint UI, Revocation, Choice;
            public IntPtr File;
            public uint Action;
            public IntPtr State, Url;
            public uint Flags, Context;
            public IntPtr Settings;
        }

        [DllImport("wintrust.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);
        [DllImport("wintrust.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DllImport("wintrust.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr provider, uint index, int counter, uint counterIndex);
        [DllImport("wintrust.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer, uint index);

        internal static bool Verify(string path, bool cacheOnly)
        {
            Guid policy = new("00AAC56B-CD44-11D0-8CC2-00C04FC295EE"); // GENERIC_VERIFY_V2
            var file = new TrustFile { Size = (uint)Marshal.SizeOf<TrustFile>(), Name = Marshal.StringToHGlobalUni(path) };
            var data = new TrustData {
                Size = (uint)Marshal.SizeOf<TrustData>(), UI = 2, Choice = 1, Action = 1,
                File = Marshal.AllocHGlobal((int)file.Size),
                Flags = cacheOnly ? 0x1010u : 0x80u // test cache only / check chain excluding root
            };
            try
            {
                Marshal.StructureToPtr(file, data.File, false);
                if (WinVerifyTrust(new IntPtr(-1), ref policy, ref data) != 0 || data.State == IntPtr.Zero) return false;
                var provider = WTHelperProvDataFromStateData(data.State);
                if (provider == IntPtr.Zero) return false;
                var signer = WTHelperGetProvSignerFromChain(provider, 0, 0, 0);
                if (signer == IntPtr.Zero) return false;
                var cert = WTHelperGetProvCertFromChain(signer, 0);
                if (cert == IntPtr.Zero) return false;
                // CRYPT_PROVIDER_CERT begins with DWORD cbStruct, then aligned PCCERT_CONTEXT.
                using var leaf = new X509Certificate2(Marshal.ReadIntPtr(cert, IntPtr.Size));
                return leaf.GetNameInfo(X509NameType.SimpleName, false) == "Microsoft Corporation" &&
                    leaf.Subject.Split(',').Any(field => field.Trim() == "O=Microsoft Corporation");
            }
            finally
            {
                if (data.State != IntPtr.Zero) { data.Action = 2; WinVerifyTrust(new IntPtr(-1), ref policy, ref data); }
                Marshal.FreeHGlobal(data.File);
                Marshal.FreeHGlobal(file.Name);
            }
        }
    }
}
