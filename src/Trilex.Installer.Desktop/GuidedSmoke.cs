using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

internal static class GuidedSmoke
{
    internal static async Task Run(string directory)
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
            Render("01-games");
            var games=window.Library.Children.OfType<Button>().ToArray();
            Button GameButton(string title) => games.Single(b =>
                ((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text.Contains(title,StringComparison.Ordinal));
            model.Offline=true;
            foreach(var (id,title,zipName) in new[]
            {
                ("borderlands3","Borderlands 3","Borderlands3VR-Basic.zip"),
                ("darkness2","The Darkness II","Darkness2VR-Basic.zip"),
                ("wonderlands","Wonderlands","WonderlandsVR-Basic.zip"),
                ("rapture","Rapture","RaptureVR-Basic.zip"),
            })
            {
                Click(GameButton(title));
                if(model.GameId!=id)throw new InvalidDataException($"{title} tile routes to the wrong game.");
                Render("game-"+id);
                await model.SaveManualZip(Path.Combine(directory,zipName),false,default);
                if(id=="darkness2")
                {
                    var rootPath=Path.Combine(directory,"owned-choice-fixture");
                    var transaction=new TransactionInstaller(Path.Combine(model.Home,"installations"),new WindowsProcessGuard());
                    var state=transaction.StateDirectory(rootPath);
                    Directory.CreateDirectory(state);
                    var choices=new InstallChoices("pl","en","en",["vr-core","polish-text","hd-textures"]);
                    Json.Write(Path.Combine(state,"installed.json"),
                        new InstallReceipt("trilex-install-v1",rootPath,id,"fixture",choices,[],"fixture"));
                    model.GameRoot=rootPath;
                    if(!model.RestoreGuidedChoices() || model.TextLanguage!="pl" || !model.HdTextures ||
                        !model.Modules.Any(m=>m.Manifest.Id=="polish-text"&&m.Selected))
                        throw new InvalidDataException("Guided upgrade discarded installed Darkness II choices.");
                }
                Click(window.Back);
            }
            Click(GameButton("Singularity VR"));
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
            if(window.Download.Content?.ToString()!="Download Full Offline ZIP")throw new InvalidDataException("ZIP choice not reflected in action.");
            Render("05-zip");
            model.Offline=true;
            model.GameRoot="";
            foreach(bool full in new[]{false,true})
                await model.SaveManualZip(Path.Combine(directory,full?"SingularityVR-Full-Offline.zip":"SingularityVR-Basic.zip"),full,default);
        }
        finally { window.Close(); }
    }
}
