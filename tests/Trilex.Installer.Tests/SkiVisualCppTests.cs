using System.ComponentModel;
using Trilex.Installer.Core;
using static Trilex.Installer.Core.SkiVisualCpp;

internal static class SkiVisualCppTests
{
    internal static async Task Run(string root)
    {
        static void Expect(bool condition, string name)
        {
            if (!condition) throw new Exception("Ski VC++: " + name);
        }
        Expect(!Inspect(root), "absent x64 DLLs");
        Expect(Arguments == "/install /passive /norestart", "never force restart");
        Expect(WindowsPrerequisites.VisualCppX64Url == "https://aka.ms/vc14/vc_redist.x64.exe", "fixed x64 URL");

        async Task Case(Result expected, string events, bool installed = false, bool offline = false,
            bool consent = true, bool trusted = true, bool after = true, int code = 0, bool uac = true)
        {
            string order = "";
            string? path = null;
            bool present = installed;
            var result = await CheckAsync(offline,
                () => { order += "A"; return consent; },
                stage => order += stage.ToString()[0],
                () => { order += "?"; return present; },
                async (file, token) =>
                {
                    order += "d"; path = file;
                    await File.WriteAllTextAsync(file, "inert test file", token);
                },
                file =>
                {
                    order += "v";
                    Expect(file == path && File.Exists(file), "verify downloaded file");
                    if (OperatingSystem.IsWindows()) Expect(!TrustedPackage(file, true), "reject unsigned package");
                    return trusted;
                },
                file =>
                {
                    order += "i";
                    Expect(file == path && File.Exists(file), "launch verified file");
                    if (!uac) throw new Win32Exception(1223);
                    present = after;
                    return Task.FromResult(code);
                }, CancellationToken.None);
            Expect(result.Status == expected && order == events, $"{expected}: {result.Status}, {order}");
            if (path != null) Expect(!File.Exists(path) && !Directory.Exists(Path.GetDirectoryName(path)), "temporary file cleanup");
        }
        await Case(Result.Ready, "?", installed: true);
        await Case(Result.Offline, "?", offline: true);
        await Case(Result.Declined, "?A", consent: false);
        await Case(Result.InvalidPackage, "?ADdVv", trusted: false);
        await Case(Result.UacCancelled, "?ADdVvIi", uac: false);
        await Case(Result.UacCancelled, "?ADdVvIi", code: 1602);
        await Case(Result.Failed, "?ADdVvIi", code: 1603);
        await Case(Result.Restart, "?ADdVvIi", code: 3010);
        await Case(Result.Restart, "?ADdVvIi", code: 1641);
        await Case(Result.Ready, "?ADdVvIi?");
        await Case(Result.Ready, "?ADdVvIi?", code: 1638);
        await Case(Result.Missing, "?ADdVvIi?", code: 1638, after: false);
        await Case(Result.Missing, "?ADdVvIi?", after: false);

        foreach (bool cancel in new[] { false, true })
        {
            string? path = null;
            using var request = new CancellationTokenSource();
            try
            {
                await CheckAsync(false, () => true, _ => { }, () => false,
                    (file, token) =>
                    {
                        path = file;
                        File.WriteAllText(file, "partial download fixture");
                        if (!cancel) throw new HttpRequestException("offline fixture");
                        request.Cancel();
                        return Task.CompletedTask;
                    },
                    _ => throw new Exception("partial file verified"), _ => throw new Exception("partial file executed"), request.Token);
                throw new Exception("incomplete download accepted");
            }
            catch (OperationCanceledException) when (cancel) { }
            catch (HttpRequestException) when (!cancel) { }
            Expect(path != null && !File.Exists(path), "interrupted download cleanup");
        }
    }
}
