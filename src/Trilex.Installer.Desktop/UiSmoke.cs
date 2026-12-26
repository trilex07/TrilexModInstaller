using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

// Own-app offscreen layout and bindings test. Does not inspect/control other windows or launch Steam.
internal static class UiSmoke
{
    public static void Run(string output)
    {
        Directory.CreateDirectory(output);var errors=new BindingErrors();PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        var rows=new List<object>();
        foreach(var language in new[]{"en","pl"})foreach(var (width,height,dpi) in new[]{(1440,960,96),(1024,740,96),(1200,900,144),(1200,900,192)})
        {
            var window=new MainWindow();var vm=(InstallerViewModel)window.DataContext;vm.UiLanguage=language;
            CheckReconstructionWarning(vm);
            if(!vm.RuntimeStatus(false).Contains(vm.L["KnownFingerprint"]) ||
               !vm.RuntimeStatus(true).Contains(vm.L["UnknownFingerprint"]) ||
               !new[]{false,true}.All(unknown=>vm.RuntimeStatus(unknown).Contains(vm.L["RuntimeNotTested"])))
                throw new InvalidDataException("Executable fingerprint and untested VR status must be shown separately");
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
            var root=(FrameworkElement)window.Content;
            root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
            var labels=Descendants(root).OfType<TextBlock>().Select(x=>x.Text).ToList();
            var details=Descendants(root).OfType<ScrollViewer>().Single(x=>x.Name=="ReviewDetails");
            if(details.VerticalScrollBarVisibility!=ScrollBarVisibility.Auto||details.MaxHeight!=230||vm.PrimaryActionLabel!=vm.L["InstallSelected"])
                throw new InvalidDataException("Single install action or bounded review scroll missing");
            if(Descendants(root).OfType<Button>().Single(x=>x.Name=="InstallAction").Visibility!=Visibility.Collapsed)
                throw new InvalidDataException("Duplicate download/install action visible in managed mode");
            if(!labels.Contains(vm.L["Options"]) || !labels.Contains(vm.L["Modules"]))throw new InvalidDataException("Localized module content missing");
            if(vm.Modules.Any(m=>m.Manifest.Id=="portable-settings"&&m.Manifest.State=="stable"))
            {
                vm.SelectAcceptedPreset();
                if(vm.Modules.Count!=12||vm.Modules.Any(m=>m.Manifest.State!="stable"||!m.Selected)||vm.TextLanguage!="pl"||vm.VoiceLanguage!="pl")throw new InvalidDataException("Complete preset incomplete");
                vm.TextLanguage="en";vm.VoiceLanguage="en";
                if(vm.Modules.Any(m=>(m.Manifest.Id is "polish-text" or "polish-dubbing")&&m.Selected))throw new InvalidDataException("Language selectors retained contradictory packs");
                vm.Modules.Single(m=>m.Manifest.Id=="polish-dubbing").Selected=true;
                if(vm.VoiceLanguage!="pl")throw new InvalidDataException("Dubbing checkbox failed to synchronize selector");
                vm.SelectAcceptedPreset();
            }
            else if(vm.Modules.Count!=7 || vm.Modules.Any(x=>x.Selectable))throw new InvalidDataException("Unapproved packs must remain unavailable");
            if(Descendants(root).OfType<Button>().Any(b=>b.Content?.ToString()==vm.LaunchLabel&&b.IsEnabled))throw new InvalidDataException("Launch enabled without managed installation");
            var bmp=new RenderTargetBitmap((int)(width*dpi/96.0),(int)(height*dpi/96.0),dpi,dpi,PixelFormats.Pbgra32);bmp.Render(root);
            var file=$"installer-{language}-{width}x{height}-{dpi}dpi.png";using(var stream=File.Create(Path.Combine(output,file))){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));encoder.Save(stream);}
            CheckInstallActivity(vm,root,output,$"{language}-{width}x{height}-{dpi}dpi");
            CheckLaunchFlow(vm,output,$"{language}-{width}x{height}-{dpi}dpi");
            vm.SelectGame("wonderlands");
            if(vm.WonderlandsOptions!=Visibility.Visible)throw new InvalidDataException("Epic selector missing");
            vm.EpicVersion=true;
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
            var epic=Descendants(root).OfType<CheckBox>().Single(x=>x.Content?.ToString()==vm.L["EpicVersion"]);
            if(epic.IsChecked!=true||!vm.EpicVersion)throw new InvalidDataException("Epic selection binding failed");
            vm.EpicVersion=false;
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
            root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
            var epicBmp=new RenderTargetBitmap((int)(width*dpi/96.0),(int)(height*dpi/96.0),dpi,dpi,PixelFormats.Pbgra32);epicBmp.Render(root);
            using(var outputImage=File.Create(Path.Combine(output,"wonderlands-"+file))){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(epicBmp));encoder.Save(outputImage);}
            if(epic.IsChecked!=false||vm.EpicVersion)throw new InvalidDataException("Steam selection binding failed");
            rows.Add(new{language,width,height,dpi,file,status="PASS",activity="install/busy controls/late progress/error/cancel PASS",reconstruction="PL/EN prompt and exception completion/verify status PASS; native modal interaction not automated",scope="WPF layout/bindings/offscreen pixels; not physical DPI/input acceptance"});
            vm.SelectGame("darkness2");
            if(vm.Modules.Count==4)
            {
                if(vm.Modules.Any(m=>m.Manifest.State!="stable"||m.Manifest.Version.Contains("preview",StringComparison.OrdinalIgnoreCase))||vm.DarknessOptions!=Visibility.Visible||vm.SingularityOptions!=Visibility.Collapsed)throw new InvalidDataException("Darkness release/options incomplete");
                var polish=vm.Modules.Single(m=>m.Manifest.Id=="polish-text");
                if(polish.Selected)throw new InvalidDataException("Polish Darkness text must be opt-in even after a Polish preset or UI language");
                polish.Selected=true;
                vm.UiLanguage=language=="pl"?"en":"pl";
                if(!vm.Modules.Single(m=>m.Manifest.Id=="polish-text").Selected)throw new InvalidDataException("Changing installer UI language must preserve explicit Darkness text selection");
                vm.Modules.Single(m=>m.Manifest.Id=="polish-text").Selected=false;
                vm.UiLanguage=language;
                root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
                var darkness=new RenderTargetBitmap((int)(width*dpi/96.0),(int)(height*dpi/96.0),dpi,dpi,PixelFormats.Pbgra32);darkness.Render(root);
                using var darkStream=File.Create(Path.Combine(output,"darkness2-"+file));var darkEncoder=new PngBitmapEncoder();darkEncoder.Frames.Add(BitmapFrame.Create(darkness));darkEncoder.Save(darkStream);
            }
            vm.SelectGame("wonderlands");
            if(vm.IsWonderlands)
            {
                if(vm.Modules.Count!=1||!vm.Modules[0].Selected||vm.DarknessOptions!=Visibility.Collapsed||vm.SingularityOptions!=Visibility.Collapsed)throw new InvalidDataException("Wonderlands adapter/options incomplete");
                vm.ManualExport=true;Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
                if(vm.InstallActionLabel!=vm.L["ExportAction"]||vm.L["ManualHint"]=="ManualHint")throw new InvalidDataException("Manual export localization missing");
                root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
                var tiny=new RenderTargetBitmap((int)(width*dpi/96.0),(int)(height*dpi/96.0),dpi,dpi,PixelFormats.Pbgra32);tiny.Render(root);
                using(var stream=File.Create(Path.Combine(output,"wonderlands-manual-"+file))){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(tiny));encoder.Save(stream);}
                vm.ManualExport=false;
            }
            vm.SelectGame(Borderlands3Runtime.GameId);
            if(!vm.IsWonderlands&&vm.WonderlandsOptions==Visibility.Visible)
            {
                vm.EpicVersion=true;
                Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
                if(epic.Visibility!=Visibility.Visible||epic.IsChecked!=true||
                   vm.EpicPackageNote!=vm.L["Borderlands3EpicPackageNote"]||
                   vm.Modules.Count!=1||!vm.Modules[0].Selected)
                    throw new InvalidDataException("Borderlands 3 store selector or required module is incomplete");
            }
            window.Close();
        }
        if(errors.Messages.Count>0)throw new InvalidDataException(string.Join("\n",errors.Messages));
        Json.Write(Path.Combine(output,"ui-report.json"),new{status="PASS",bindingErrors=errors.Messages,rows});
    }
    static void CheckLaunchFlow(InstallerViewModel vm,string output,string name)
    {
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        foreach(var id in new[]{"singularity","darkness2","wonderlands","rapture"})
        {
            vm.SelectGame(id);
            var game=(GameManifest)typeof(InstallerViewModel).GetProperty("Game",flags)!.GetValue(vm)!;
            var folder=Path.GetFullPath(Path.Combine(output,"launch-fixtures",name,id));
            var exe=Paths.Safe(folder,game.Executable);Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
            File.WriteAllText(exe,"synthetic launch fixture; never executed");
            vm.GameRoot=folder;
            var location=new GameLocation(folder,"Manual",false,"Synthetic accepted unknown build",Paths.Hash(exe));
            typeof(InstallerViewModel).GetField("location",flags)!.SetValue(vm,location);
            var calls=0;
            void Start(ProcessStartInfo start)
            {
                if(!vm.Busy||vm.CanLaunch||start.FileName!=exe)throw new InvalidDataException("Launch escaped busy wrapper or selected wrong EXE");
                calls++;
            }
            vm.Run(ct=>{vm.Launch(Start);return Task.CompletedTask;}).GetAwaiter().GetResult();
            if(calls!=0)throw new InvalidDataException("Launch allowed without receipt");
            var installer=new TransactionInstaller(Path.Combine(vm.Home,"installations"),new WindowsProcessGuard());
            var state=installer.StateDirectory(folder);Directory.CreateDirectory(state);
            var receipt=new InstallReceipt("trilex-install-v1",folder,id,"fixture",new("en","en","en",[]),[],"fixture",ExecutableConsent:new(folder,location.ExeHash!));
            Json.Write(Path.Combine(state,"installed.json"),receipt);
            if(!vm.CanLaunch||vm.StartGameVisibility==Visibility.Visible)throw new InvalidDataException("Reviewed launch unavailable before operation");
            vm.Run(ct=>{vm.Launch(Start);return Task.CompletedTask;}).GetAwaiter().GetResult();
            if(calls!=1||!vm.CanLaunch||vm.StartGameVisibility!=Visibility.Visible||vm.CancelVisibility==Visibility.Visible)throw new InvalidDataException("Busy wrapper refused valid launch");
            File.AppendAllText(exe,"changed");
            vm.Run(ct=>{vm.Launch(Start);return Task.CompletedTask;}).GetAwaiter().GetResult();
            if(calls!=1||!vm.Activity.Contains("Executable changed after review"))throw new InvalidDataException("Launch accepted changed executable");
        }
        vm.SelectGame("singularity");
        File.WriteAllText(Path.Combine(output,"launch-"+name+".txt"),"PASS all three games: busy wrapped launch, accepted unknown EXE, missing receipt refusal and changed EXE refusal; no process started");
    }
    static void CheckReconstructionWarning(InstallerViewModel vm)
    {
        var build=new GameLocation("GOG or disc folder","Manual",false,"Unverified",new string('D',64));
        var buildWarning=vm.UnverifiedExecutableText(build);
        if(!buildWarning.Contains(build.Root)||!buildWarning.Contains(build.ExeHash!)||vm.L["UnverifiedTitle"]=="UnverifiedTitle"||buildWarning.Contains("UnverifiedWarning"))throw new InvalidDataException("Executable warning omitted build identity or localization");
        var warning=new ReconstructionWarning("RvGame/CookedPC/test.xxx","owned.xxx","none","original",5,new string('A',64),new string('B',64));
        var message=vm.MismatchText(warning);
        if(!message.Contains(warning.Path)||!message.Contains(warning.ExpectedSha256)||!message.Contains(warning.ActualSha256)||vm.L["MismatchTitle"]=="MismatchTitle"||message.Contains("MismatchWarning"))throw new InvalidDataException("Mismatch warning omitted identity, hashes or localization");
        var receipt=new InstallReceipt("trilex-install-v1","synthetic","singularity","test",new("en","en","en",[]),[],"synthetic",[warning]);
        if(!vm.CompletionText(receipt).Contains(vm.L["InstalledExceptions"])||vm.CompletionText(receipt).Contains(vm.L["Done"])||!vm.VerificationText([],receipt).Contains(vm.L["VerifiedExceptions"])||!vm.VerificationText([],receipt).Contains(warning.Path))throw new InvalidDataException("Accepted mismatch was presented as clean verification");
        if(vm.VerificationText([warning.Path],receipt).Contains(vm.L["VerifiedExceptions"]))throw new InvalidDataException("Exception status concealed later file damage");
        var clean=receipt with{ReconstructionWarnings=null};
        if(!vm.CompletionText(clean).Contains(vm.L["Done"])||vm.VerificationText([],clean)!=vm.L["Verified"])throw new InvalidDataException("Strict-mode completion regressed");
    }
    static void CheckInstallActivity(InstallerViewModel vm,FrameworkElement root,string output,string name)
    {
        var completion=new TaskCompletionSource();IProgress<ProgressInfo>? progress=null;
        var operation=vm.Run(ct=>{progress=vm.BeginInstallProgress("synthetic-ui-test");return completion.Task;});
        var language=vm.UiLanguage;
        vm.UiLanguage=language;vm.UiLanguage=language=="pl"?"en":"pl";
        progress!.Report(new("Extract","vr-core",1,12));progress.Report(new("Prepare","Binaries/texture.dds",47,178));
        progress.Report(new("TextureConvert","HD textures",17,64));
        Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);root.UpdateLayout();
        if(!vm.Busy||vm.Activity!=vm.L["Installing"]||vm.UiLanguage!=language||vm.Percent!=0)throw new InvalidDataException("Installation message reset or displayed misleading phase percentage");
        if(!vm.WorkDetail.EndsWith("17 / 64"))throw new InvalidDataException("Texture progress missing");
        var activity=Descendants(root).OfType<FrameworkElement>().Single(x=>x.Name=="ActivityPanel");
        for(DependencyObject? parent=activity;parent is not null;parent=VisualTreeHelper.GetParent(parent))
            if(parent is ScrollViewer)throw new InvalidDataException("Activity still scrolls out of view");
        var bounds=activity.TransformToAncestor(root).TransformBounds(new Rect(0,0,activity.ActualWidth,activity.ActualHeight));
        if(bounds.Bottom>root.ActualHeight||bounds.Top<0)throw new InvalidDataException("Activity clipped below window");
        if(Descendants(root).OfType<Button>().Single(b=>b.Content?.ToString()==vm.L["Back"]).IsEnabled||Descendants(root).OfType<ComboBox>().Single(c=>System.Windows.Automation.AutomationProperties.GetName(c)=="Installer language").IsEnabled)throw new InvalidDataException("Busy navigation/language guard missing");
        if(!Descendants(root).OfType<Button>().Single(b=>b.Content?.ToString()==vm.L["Cancel"]).IsEnabled||!Descendants(root).OfType<ProgressBar>().Single().IsIndeterminate)throw new InvalidDataException("Busy feedback/cancellation unavailable");
        Descendants(root).OfType<TextBlock>().Single(t=>t.Text==vm.L["Installing"]).BringIntoView();root.UpdateLayout();
        var busyBitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);busyBitmap.Render(root);
        using(var stream=File.Create(Path.Combine(output,"installing-"+name+".png"))){var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(busyBitmap));encoder.Save(stream);}
        completion.SetException(new IOException("synthetic precise failure"));
        Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);operation.GetAwaiter().GetResult();
        var error=vm.L["Error"]+": synthetic precise failure";vm.UiLanguage=language;
        progress.Report(new("Install","late queued diagnostic",178,178));
        Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);
        if(vm.Busy||vm.Activity!=error||Descendants(root).OfType<ProgressBar>().Single().IsIndeterminate)throw new InvalidDataException("Error result overwritten by language/progress or busy animation retained");
        var cancelled=vm.Run(ct=>Task.Delay(Timeout.Infinite,ct));vm.Cancel();
        Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.Background);cancelled.GetAwaiter().GetResult();
        if(vm.Busy||vm.Activity!=vm.L["Cancelled"])throw new InvalidDataException("Cancellation status not restored");
    }
    static IEnumerable<DependencyObject> Descendants(DependencyObject root){for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);yield return child;foreach(var nested in Descendants(child))yield return nested;}}
    sealed class BindingErrors : TraceListener
    {
        public List<string> Messages{get;}=[];
        public override void Write(string? message){if(!string.IsNullOrWhiteSpace(message))Messages.Add(message);}
        public override void WriteLine(string? message)=>Write(message);
    }
}
