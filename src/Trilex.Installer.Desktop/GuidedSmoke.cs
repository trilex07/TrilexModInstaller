using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Trilex.Installer.Desktop;

internal static class GuidedSmoke
{
    internal static async Task Run(string directory,bool marthaOnly=false,bool crisolOnly=false,bool kf3Only=false)
    {
        if (Directory.Exists(directory)) throw new IOException("Choose a new smoke output folder.");
        Directory.CreateDirectory(directory);
        var window = new GuidedWindow();
        try
        {
            var model = (InstallerViewModel)window.DataContext;
            var root = (FrameworkElement)window.Content;
            void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
            void Render(string name)
            {
                root.Measure(new Size(1100,710));
                root.Arrange(new Rect(0,0,1100,710));
                root.UpdateLayout();
                var image = new RenderTargetBitmap(1100,710,96,96,PixelFormats.Pbgra32);
                image.Render(root);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using var file = File.Create(Path.Combine(directory,name+".png"));
                encoder.Save(file);
            }
            if(Environment.GetEnvironmentVariable("TRILEX_UPDATE_FIXTURE")=="1")
            {
                if(string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TRILEX_HOME")))throw new InvalidOperationException();
                model.UiLanguage="en";
                model.SelectGame("singularity");
                window.ShowInstallOptions();
                var folder=Path.GetFullPath(Path.Combine(directory,"synthetic-game"));
                Directory.CreateDirectory(folder);
                var state=new Core.TransactionInstaller(Path.Combine(model.Home,"installations"),new WindowsProcessGuard()).StateDirectory(folder);
                Directory.CreateDirectory(state);
                var receipt=new Core.InstallReceipt("trilex-install-v1",folder,"singularity","v17-20261227",new("pl","pl","en",["polish-text","polish-dubbing"]),[],"fixture");
                var path=Path.Combine(state,"installed.json");
                Core.Json.Write(path,receipt);
                model.GameRoot=folder;
                Render("update-available");
                if(window.UpdateMod.Visibility!=Visibility.Visible || window.UpdateNow.Visibility!=Visibility.Visible ||
                   !model.RestoreUpdateChoices() || model.TextLanguage!="pl" || model.VoiceLanguage!="pl" ||
                   !model.Modules.Any(m=>m.Manifest.Id=="polish-dubbing"&&m.Selected))
                    throw new InvalidDataException("Update choices or controls missing");
                model.GameRoot="";
                Core.Json.Write(path,receipt with {Version=model.ReleasedGames.Single(g=>g.Id=="singularity").Modules.First(m=>m.Required).Version});
                model.GameRoot=folder;
                Render("current");
                if(!window.ModStatus.Text.Contains("could not check"))throw new InvalidDataException("Missing current status");
                if(window.UpdateMod.Visibility!=Visibility.Collapsed || model.RestoreUpdateChoices())throw new InvalidDataException("Current mod offered update");
                model.GameRoot="";
                Core.Json.Write(path,receipt with {Version="v999-20261229"});
                model.GameRoot=folder;
                window.UpdateLayout();
                if(window.UpdateMod.Visibility!=Visibility.Collapsed || model.RestoreUpdateChoices())throw new InvalidDataException("Downgrade offered as update");
                File.Delete(path);
                return;
            }
            Render("01-games");
            var games=window.Library.Children.OfType<Button>();
            if(crisolOnly)
            {
                var tile=games.Single(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text=="Crisol VR");
                window.PageScroll.ScrollToEnd();
                Render("02-crisol-tile");
                Click(tile);
                if(model.GameId!=Core.CrisolRuntime.GameId || model.HasFullPackage)
                    throw new InvalidDataException("Crisol tile or package mismatch");
                Render("03-crisol-method");
                window.ShowInstallOptions();
                if(window.MarthaLaunch.Visibility!=Visibility.Visible || window.CustomCard.Visibility!=Visibility.Collapsed ||
                    !window.MarthaArguments.Text.EndsWith("Launch-CrisolVR.ps1\" %command%"))
                    throw new InvalidDataException("Incorrect Crisol launch instructions");
                Render("04-crisol-install");
                model.Offline=true;
                await model.SaveManualZip(Path.Combine(directory,"CrisolVR-Basic.zip"),false,default);
                return;
            }
            if(kf3Only)
            {
                var tile=games.Single(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text=="Killing Floor 3 VR");
                window.PageScroll.ScrollToEnd();
                Render("02-kf3-tile");
                Click(tile);
                if(model.GameId!=Core.Kf3Runtime.GameId || model.HasFullPackage)
                    throw new InvalidDataException("Killing Floor 3 tile or package mismatch");
                Render("03-kf3-method");
                window.ShowInstallOptions();
                if(window.MarthaLaunch.Visibility!=Visibility.Visible || window.CustomCard.Visibility!=Visibility.Collapsed ||
                    window.SteamOptions.Visibility!=Visibility.Collapsed || !window.LaunchHint.Text.Contains(model.L["GuidedKf3Launch"]))
                    throw new InvalidDataException("Incorrect Killing Floor 3 launch instructions");
                Render("04-kf3-install");
                await CheckStartGame(window,model,directory,Render);
                model.Offline=true;
                await model.SaveManualZip(Path.Combine(directory,"KF3VR-Basic.zip"),false,default);
                return;
            }
            if(marthaOnly)
            {
                var tile=games.Single(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text=="Martha Is Dead VR");
                window.PageScroll.ScrollToEnd();
                Render("02-martha-tile");
                Click(tile);
                if(model.GameId!=Core.MarthaRuntime.GameId || model.HasFullPackage)
                    throw new InvalidDataException("Martha tile or package mismatch");
                Render("03-martha-method");
                window.ShowInstallOptions();
                if(window.MarthaLaunch.Visibility!=Visibility.Visible || window.CustomCard.Visibility!=Visibility.Collapsed ||
                    window.MarthaArguments.Text!=Core.MarthaRuntime.LaunchOptions)
                    throw new InvalidDataException("Incorrect Martha launch instructions");
                Render("04-martha-install");
                if(window.PageScroll.VerticalOffset!=0)throw new InvalidDataException("Martha heading is offscreen");
                model.Offline=true;
                await model.SaveManualZip(Path.Combine(directory,"MarthaVR-Basic.zip"),false,default);
                return;
            }
            var bl3=games.Single(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text.Contains("Borderlands 3"));
            Click(bl3);
            if(model.GameId!="borderlands3")throw new InvalidDataException("Borderlands 3 tile routes to the wrong game.");
            Render("06-borderlands3");
            model.Offline=true;
            await model.SaveManualZip(Path.Combine(directory,"Borderlands3VR-Basic.zip"),false,default);
            Click(window.Back);
            Click(games.Single(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text=="Singularity VR"));
            Render("02-method");
            Click(((StackPanel)((Border)window.Methods.Children[0]).Child).Children.OfType<Button>().Single());
            while(model.Busy)await Task.Delay(25);
            if(window.Modes.Visibility!=Visibility.Visible || model.Modules.Any(m=>m.Selectable&&m.Selected))
                throw new InvalidDataException("Basic VR must start with no optional modules.");
            Render("03-install");
            Click(((StackPanel)((Border)window.Modes.Children[1]).Child).Children.OfType<Button>().Single());
            foreach(var m in model.Modules.Where(m=>m.Manifest.Id is "hd-textures" or "audio-remaster"))m.Selected=true;
            var polish=model.Modules.Single(m=>m.Manifest.Id=="polish-dubbing");
            polish.Selected=true;
            if(model.TextLanguage!="pl"||model.VoiceLanguage!="pl")throw new InvalidDataException("Polish dubbing requires Polish text.");
            model.TextLanguage="en";
            if(polish.Selected)throw new InvalidDataException("Dubbing must follow text dependency.");
            await Dispatcher.Yield(DispatcherPriority.DataBind);
            Render("04-custom");
            Click(window.Back);Click(window.Back);
            Click(((StackPanel)((Border)window.Methods.Children[1]).Child).Children.OfType<Button>().Single());
            window.Full.IsChecked=true;
            if(window.Download.Content?.ToString()!=model.L["GuidedDownloadFull"])throw new InvalidDataException("ZIP choice not reflected in action.");
            Render("05-zip");
            model.Offline=true;
            model.GameRoot="";
            foreach(bool full in new[]{false,true})
                await model.SaveManualZip(Path.Combine(directory,full?"SingularityVR-Full-Offline.zip":"SingularityVR-Basic.zip"),full,default);
        }
        finally { window.Close(); }
    }
    // The button beside the progress bar, with a synthetic game folder and receipt: nothing is installed or started.
    static async Task CheckStartGame(GuidedWindow window,InstallerViewModel model,string directory,Action<string> render)
    {
        const System.Reflection.BindingFlags Private=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        void Expect(bool start,bool cancel,string when)
        {
            window.Feedback.Visibility=Visibility.Visible;
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
            if((window.StartGame.Visibility==Visibility.Visible)!=start || (window.CancelWork.Visibility==Visibility.Visible)==start || (!start&&window.CancelWork.IsEnabled!=cancel))
                throw new InvalidDataException("Wrong button beside the progress bar "+when);
        }
        Expect(false,false,"before an installation");
        var game=(Core.GameManifest)typeof(InstallerViewModel).GetProperty("Game",Private)!.GetValue(model)!;
        var folder=Path.GetFullPath(Path.Combine(directory,"start-game-fixture"));
        Directory.CreateDirectory(folder);
        model.GameRoot=folder;
        typeof(InstallerViewModel).GetField("location",Private)!.SetValue(model,new Core.GameLocation(folder,"Manual",true,"Synthetic",game.ExeSha256[0]));
        var state=new Core.TransactionInstaller(Path.Combine(model.Home,"installations"),new WindowsProcessGuard()).StateDirectory(folder);
        Directory.CreateDirectory(state);
        Core.Json.Write(Path.Combine(state,"installed.json"),new Core.InstallReceipt("trilex-install-v1",folder,game.Id,"fixture",new("en","en","en",[]),[],"fixture"));
        await model.Run(_=>Task.CompletedTask);
        Expect(false,false,"before this installation, with the mod already there");
        await model.Run(_=>{model.Finish("Installed files verified.");Expect(false,true,"while the installer is still working");return Task.CompletedTask;});
        Expect(true,false,"after an installation");
        render("05-kf3-finished");
        File.Delete(Path.Combine(state,"installed.json"));
        await model.Run(_=>Task.CompletedTask);
        Expect(false,false,"after an uninstall");
        model.GameRoot="";
    }
}
