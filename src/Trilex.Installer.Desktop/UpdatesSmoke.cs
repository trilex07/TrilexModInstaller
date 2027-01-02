using System.Net;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

// An installer that stays open while a mod is released: the button has to find the new version, and without an answer nothing may be called up to date.
internal static class UpdatesSmoke
{
    private sealed class ReleasePage : HttpMessageHandler
    {
        internal byte[]? List;      // the signed mod list. Null: the page answers, the list does not
        internal bool Online=true;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            if(!Online)throw new HttpRequestException("No connection");
            const string repo="https://github.com/trilex07/TrilexModInstaller/releases/";
            var tag="installer-"+InstallerViewModel.InstallerVersion.ToString(3);
            if(!request.RequestUri!.AbsoluteUri.EndsWith("/releases/latest",StringComparison.Ordinal))
                return Task.FromResult(List is null?new HttpResponseMessage(HttpStatusCode.ServiceUnavailable):new(HttpStatusCode.OK){Content=new ByteArrayContent(List)});
            var page=JsonSerializer.Serialize(new{tag_name=tag,html_url=repo+"tag/"+tag,assets=new[]{"catalog.signed.json","catalog-c10.signed.json"}
                .Select(name=>new{name,browser_download_url=repo+"download/"+tag+"/"+name})});
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(page)});
        }
    }
    internal static async Task Run(string directory,string older,string newer)
    {
        if(Directory.Exists(directory))throw new IOException("Choose a new smoke output folder.");
        if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TRILEX_HOME")))throw new InvalidOperationException("TRILEX_HOME must name a test folder.");
        Directory.CreateDirectory(directory);
        var server=new ReleasePage{List=File.ReadAllBytes(older)};
        using var http=new HttpClient(server);
        var window=new GuidedWindow(null,http);
        try
        {
            var model=(InstallerViewModel)window.DataContext;
            var root=(FrameworkElement)window.Content;
            var report=new List<string>();
            async Task Press()
            {
                window.UpdateNow.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,window.UpdateNow));
                if(!model.Busy&&server.Online&&server.List is not null&&model.UpdateStatus==model.L["UpdatesChecking"])throw new InvalidDataException("The check did not start");
                while(model.Busy)await Task.Delay(10);
                await Task.Delay(50);
            }
            void Expect(string when,string status,string? current,string? update)
            {
                root.Measure(new Size(1100,710));root.Arrange(new Rect(0,0,1100,710));root.UpdateLayout();
                var image=new RenderTargetBitmap(1100,710,96,96,PixelFormats.Pbgra32);image.Render(root);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
                using(var file=File.Create(Path.Combine(directory,$"{report.Count+1:00}.png")))encoder.Save(file);
                var shown=window.UpdateMod.Visibility==Visibility.Visible?window.UpdateMod.Content?.ToString():null;
                report.Add($"{when}: {model.UpdateStatus} | {window.ModStatus.Text} | {shown}");
                if(model.UpdateStatus!=status||window.ModStatus.Text!=(current??"")||shown!=update)throw new InvalidDataException(string.Join("\n",report));
            }
            static string Version(Catalog c)=>c.Games.Single(g=>g.Id==CrisolRuntime.GameId).Modules.Single(m=>m.Required).Version;
            Catalog Shown()=>(Catalog)typeof(InstallerViewModel).GetField("catalog",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(model)!;
            model.UiLanguage="en";
            var l=model.L;
            await Press();
            var first=Version(Shown());
            model.SelectGame(CrisolRuntime.GameId);
            window.ShowInstallOptions();
            var folder=Directory.CreateDirectory(Path.GetFullPath(Path.Combine(directory,"synthetic-game"))).FullName;
            var state=Directory.CreateDirectory(new TransactionInstaller(Path.Combine(model.Home,"installations"),new WindowsProcessGuard()).StateDirectory(folder)).FullName;
            void Installed(string version)
            {
                model.GameRoot="";
                Json.Write(Path.Combine(state,"installed.json"),new InstallReceipt("trilex-install-v1",folder,CrisolRuntime.GameId,version,new("en","en","en",[]),[],"fixture"));
                model.GameRoot=folder;
            }
            string Up(string v)=>string.Format(l["ModCurrent"],"v"+v);
            Installed(first);
            Expect("first list",l["UpdatesNone"],Up(first),null);
            server.List=File.ReadAllBytes(newer);
            await Press();
            var second=Version(Shown());
            if(first==second)throw new InvalidDataException("Both catalogs hold the same Crisol version");
            Expect("after a release, with the installer left open",string.Format(l["UpdatesMod"],"Crisol VR"),null,l["UpdateMod"]+" v"+second);
            if(model.GameRoot!=folder||window.Modes.Visibility!=Visibility.Visible)throw new InvalidDataException("The check left the page");
            Installed(second);
            model.RefreshUpdateStatus();
            Expect("after the update",l["UpdatesNone"],Up(second),null);
            server.List=null;
            await Press();
            Expect("list unavailable",l["UpdatesNoModList"],string.Format(l["ModUnchecked"],"v"+second),null);
            server.Online=false;
            await Press();
            Expect("no connection",l["UpdatesUnknown"],string.Format(l["ModUnchecked"],"v"+second),null);
            model.UiLanguage="pl";
            Expect("no connection, Polish",l["UpdatesUnknown"],string.Format(l["ModUnchecked"],"v"+second),null);
            server.Online=true;server.List=File.ReadAllBytes(newer);
            await Press();
            Expect("connection is back",l["UpdatesNone"],Up(second),null);
            Installed(first);
            Directory.Delete(folder);
            model.RefreshUpdateStatus();
            if(model.UpdateStatus!=l["UpdatesNone"])throw new InvalidDataException("A deleted game counts as an outdated mod");
            File.WriteAllLines(Path.Combine(directory,"PASS.txt"),report);
        }
        finally{window.Close();}
    }
}
