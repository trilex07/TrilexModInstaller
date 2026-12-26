using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;

public partial class GuidedWindow : Window
{
    private enum Page { Games, Method, Install, Custom, Zip, Portable }
    private Page page;
    private readonly InstallerViewModel vm;
    private readonly ManualKit? kit;
    internal GuidedWindow(ManualKit? kit = null)
    {
        InitializeComponent();
        this.kit = kit;
        vm = new InstallerViewModel(kit != null);
        DataContext = vm;
        vm.UiLanguage = "en";
        if (kit != null)
        {
            if (!vm.ReleasedGames.Any(g => g.Id == kit.GameId)) throw new InvalidDataException("Game missing from the signed catalog.");
            vm.SelectGame(kit.GameId);
            vm.ManualExport = true;
            vm.SelectPackage(kit.Full);
            Navigate(Page.Portable);
            Loaded += async (_,_) => await vm.Run(vm.Detect);
        }
        else
        {
            PopulateLibrary();
            Navigate(Page.Games);
            Loaded += async (_,_) => {await vm.Run(vm.RefreshGuidedLibrary);vm.RefreshUpdateStatus();PopulateLibrary();};
        }
        // A manual kit is tied to the files beside it, so it is not updated in place.
        if (kit != null) UpdateArea.Visibility = Visibility.Collapsed;
        Closing += (_,e) => { if(vm.Busy){vm.Cancel();e.Cancel=true;} else vm.Dispose(); };
    }

    private async void Update_Click(object sender,RoutedEventArgs e)
    {
        var executable=Environment.ProcessPath;
        if(executable==null||vm.Busy||vm.AvailableUpdate==null)return;
        if(MessageBox.Show(this,$"Download version {vm.AvailableUpdate.ToString(3)} (about 190 MB) and restart the installer?",
            "Trilex Mod Installer",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(ct=>vm.SelfUpdate(executable,ct));
        if(!vm.UpdateApplied)return;
        Process.Start(new ProcessStartInfo(executable){UseShellExecute=true});
        Close();
    }

    private void PopulateLibrary()
    {
        Library.Children.Clear();
        foreach (var game in vm.ReleasedGames)
        {
            var card = new StackPanel();
            var cover = SteamRoots.FindCover(SteamRoots.Discover(), game.SteamAppId);
            if (cover != null)
            {
                try { card.Children.Add(new Image { Source=new BitmapImage(new Uri(Path.GetFullPath(cover))), Height=94, Stretch=Stretch.UniformToFill }); }
                catch(Exception ex) when(ex is IOException or NotSupportedException or System.FormatException) { }
            }
            card.Children.Add(new TextBlock{Text=game.Name,FontSize=21,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12)});
            var button=new Button{Content=card,Margin=new Thickness(0,0,12,12),Padding=new Thickness(5),HorizontalContentAlignment=HorizontalAlignment.Stretch};
            button.Click += (_,_) => {vm.SelectGame(game.Id);Navigate(Page.Method);};
            Library.Children.Add(button);
        }
    }

    private void Navigate(Page target)
    {
        page=target;
        if(page!=Page.Games)PageScroll.ScrollToTop();
        static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
        Library.Visibility=Show(page==Page.Games); Methods.Visibility=Show(page==Page.Method);
        Folder.Visibility=Show(page is Page.Install or Page.Portable); Modes.Visibility=Show(page==Page.Install);
        Options.Visibility=Show(page==Page.Custom); ZipOptions.Visibility=Show(page==Page.Zip);
        Prepare.Visibility=Show(page==Page.Portable); Manage.Visibility=Show(page is Page.Install or Page.Games);
        Toolkit.Visibility=Show(page is Page.Install or Page.Games or Page.Portable);
        Feedback.Visibility=Visibility.Collapsed;
        Back.Visibility=Show(page is not (Page.Games or Page.Portable));
        Back.Content=page switch {Page.Method=>"‹   Change game",Page.Custom=>"‹   Back to installation",_=>"‹   Back to install options"};
        Heading.Text=page==Page.Games?"Choose a game":vm.GameName;
        Hint.Text=page switch {
            Page.Games=>"Select the game you want to play in VR.",
            Page.Method=>"How would you like to install the mod?",
            Page.Install=>"Automatic installation",
            Page.Custom=>"Choose add-ons. Basic VR is included.",
            Page.Zip=>"Choose a package to download.",
            _=>kit?.Full==true?"Prepare Full Offline files":"Prepare Basic VR files"};
        if(page==Page.Install)
        {
            var martha=vm.GameId==MarthaRuntime.GameId;
            var crisol=vm.GameId==CrisolRuntime.GameId;
            var kf3=vm.GameId==Kf3Runtime.GameId;
            CustomCard.Visibility=Show(!martha&&!crisol&&!kf3);
            MarthaLaunch.Visibility=Show(martha||crisol||kf3);
            SteamOptions.Visibility=Show(!kf3);
            LaunchHint.Text=kf3
                ? "Start Steam and connect your headset: Quest 3 through Virtual Desktop or SteamVR, PS VR2 through SteamVR. Then use Run the game. It finds the headset by itself and starts offline solo, without the anti-cheat. To play online, start the game from Steam as usual."
                : crisol
                ? "Start Steam, connect your headset, then use Run the game. A normal start from Steam stays flat unless you set these launch options. They show your folder once the game is found."
                : "Connect your headset. For Quest 3 at 72 Hz, disable Synchronous Spacewarp in Virtual Desktop.";
            MarthaArguments.Text=crisol?CrisolRuntime.SteamLaunchOptions(vm.GameRoot.Length>0?vm.GameRoot:@"C:\Crisol Theater of Idols"):MarthaRuntime.LaunchOptions;
            QuickDescription.Text=martha
                ? "Install Martha Is Dead VR for Steam with OpenXR stereo, motion controls and a 25% central DLAA region. Hold both sticks to recenter."
                : kf3 ? "Install Killing Floor 3 VR for Steam with OpenXR stereo, tracked hands, motion controls and manual reloading. Offline solo only. The game's license does not allow mods, so you use it at your own risk."
                : crisol ? "Install Crisol VR for Steam with OpenXR stereo, tracked hands, motion controls and the in-game VR Settings. Hold both sticks to recenter."
                : "Install Basic VR with the original textures and audio.";
        }
        if(page==Page.Custom)
        {
            var extras=vm.Modules.Where(m=>!m.Manifest.Required && !(vm.GameId=="darkness2" && m.Manifest.Id=="darkness-menu")).ToList();
            Extras.ItemsSource=extras;
            NoExtras.Visibility=Show(extras.Count==0 && vm.GameId!="darkness2");
        }
        if(page==Page.Zip)
        {
            FullCard.Visibility=Show(vm.HasFullPackage);
            FullDetail.Text=vm.IsSingularity?"Basic VR, HD textures, remastered audio and VR HUD.": "Basic VR and available visual add-ons for this game.";
            Basic.IsChecked=true;
            UpdateDownloadLabel();
        }
    }
    private void Back_Click(object sender,RoutedEventArgs e) => Navigate(page switch {Page.Method=>Page.Games,Page.Custom=>Page.Install,_=>Page.Method});
    internal void ShowInstallOptions() => Navigate(Page.Install);
    private async void InstallMethod_Click(object sender,RoutedEventArgs e)
    {
        ShowInstallOptions();
        await vm.Run(vm.Detect);
        vm.SelectPackage(false);
        if(vm.GameId==CrisolRuntime.GameId)ShowInstallOptions(); // The launch options name the detected folder.
    }
    private void ZipMethod_Click(object sender,RoutedEventArgs e)=>Navigate(Page.Zip);
    private void Custom_Click(object sender,RoutedEventArgs e)=>Navigate(Page.Custom);
    private void UpdateDownloadLabel()=>Download.Content=Full.IsChecked==true?"Download Full Offline ZIP":"Download Basic VR ZIP";
    private void PackageChanged(object sender,RoutedEventArgs e){if(Download!=null)UpdateDownloadLabel();}
    private async void Browse_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select the game folder"};
        if(dialog.ShowDialog(this)==true){vm.GameRoot=dialog.FolderName;await vm.Run(vm.Validate);if(vm.DetectionStatus.Length==0)Feedback.Visibility=Visibility.Visible;}
    }
    private async Task Install(bool basic)
    {
        if(basic)vm.SelectPackage(false);
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(async ct=>{await vm.Review(ct);await vm.Execute(ct,vm.NeedsRepair);await vm.AfterInstall(ct);});
    }
    private async void MarthaLaunch_Click(object sender,RoutedEventArgs e)
    {
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(_=>{vm.Launch();return Task.CompletedTask;});
    }
    private async void Quick_Click(object sender,RoutedEventArgs e)=>await Install(true);
    private async void InstallCustom_Click(object sender,RoutedEventArgs e)=>await Install(false);
    private async void Download_Click(object sender,RoutedEventArgs e)
    {
        bool full=Full.IsChecked==true;
        var dialog=new SaveFileDialog{Title="Save offline ZIP",Filter="ZIP archive|*.zip",FileName=$"{vm.GameId}-VR-{(full?"Full-Offline":"Basic")}.zip"};
        if(dialog.ShowDialog(this)!=true)return;
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(ct=>vm.SaveManualZip(dialog.FileName,full,ct));
    }
    private async void Prepare_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Choose a separate output folder for the manual files"};
        if(dialog.ShowDialog(this)!=true)return;
        vm.ExportParent=dialog.FolderName;
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(async ct=>{await vm.ManualInstall(ct);await vm.Execute(ct);});
    }
    private void Cancel_Click(object sender,RoutedEventArgs e)=>vm.Cancel();
    private async void Toolkit_Click(object sender,RoutedEventArgs e)=>await vm.Run(vm.ConfigurePsvr2);
    private async void Calibrate_Click(object sender,RoutedEventArgs e)=>await vm.Run(vm.CalibratePsvr2);
    private async void Locate_Click(object sender,RoutedEventArgs e)=>await vm.Run(vm.LocatePsvr2);
    private async void Manage_Click(object sender,RoutedEventArgs e)
    {
        var advanced=new MainWindow(vm.GameId){Owner=this};
        advanced.ShowDialog();
        await vm.Run(vm.RefreshGuidedLibrary);
        PopulateLibrary();
        Navigate(Page.Games);
    }
}
