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
    internal GuidedWindow(ManualKit? kit = null, System.Net.Http.HttpClient? http = null)
    {
        InitializeComponent();
        this.kit = kit;
        vm = new InstallerViewModel(kit != null, http);
        DataContext = vm;
        vm.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName != nameof(InstallerViewModel.UiLanguage)) return;
            if (kit == null && vm.UpdateStatus.Length > 0) vm.RefreshUpdateStatus();
            RefreshPageText();
        };
        if (kit != null)
        {
            if (!vm.ReleasedGames.Any(g => g.Id == kit.GameId)) throw new InvalidDataException(vm.L["GuidedMissing"]);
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
            Loaded += async (_,_) => await CheckForUpdates(20);
        }
        // A manual kit is tied to the files beside it, so it is not updated in place.
        if (kit != null) UpdateArea.Visibility = Visibility.Collapsed;
        Closing += (_,e) => { if(vm.Busy){vm.Cancel();e.Cancel=true;} else vm.Dispose(); };
    }

    // Reads the online mod list and the installer version, then shows both on the page that is open.
    private async Task CheckForUpdates(int seconds)
    {
        var game=vm.GameId;
        await vm.Run(ct=>vm.CheckForUpdates(ct,seconds));
        PopulateLibrary();
        if(vm.GameId!=game&&page!=Page.Games)Navigate(Page.Games); // The game has left the list.
        else RefreshPageText();
    }

    private async void Update_Click(object sender,RoutedEventArgs e)
    {
        var executable=Environment.ProcessPath;
        if(executable==null||vm.Busy)return;
        // Somebody who waits for the answer may have a slow connection, so longer than at the start.
        await CheckForUpdates(60);
        if(vm.AvailableUpdate==null)return;
        if(MessageBox.Show(this,string.Format(vm.L["GuidedUpdatePrompt"], vm.AvailableUpdate.ToString(3)),
            "Trilex Mod Installer",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(ct=>vm.SelfUpdate(executable,ct));
        if(!vm.UpdateApplied)return;
        Process.Start(new ProcessStartInfo(executable){UseShellExecute=true});
        Close();
    }

    private void Ski_Click(object sender,RoutedEventArgs e)
        => new SkiWindow(vm.Home, vm.UiLanguage, vm.Offline, language => vm.UiLanguage = language) { Owner=this }.ShowDialog();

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

    private static Visibility Shown(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private void Navigate(Page target)
    {
        page=target;
        if(page!=Page.Games)PageScroll.ScrollToTop();
        SkiCard.Visibility=Shown(page==Page.Games);
        Library.Visibility=Shown(page==Page.Games); Methods.Visibility=Shown(page==Page.Method);
        Folder.Visibility=Shown(page is Page.Install or Page.Portable); Modes.Visibility=Shown(page==Page.Install);
        Options.Visibility=Shown(page==Page.Custom); ZipOptions.Visibility=Shown(page==Page.Zip);
        Prepare.Visibility=Shown(page==Page.Portable); Manage.Visibility=Shown(page is Page.Install or Page.Games);
        Toolkit.Visibility=Shown(page is Page.Install or Page.Games or Page.Portable);
        Feedback.Visibility=Visibility.Collapsed;
        Back.Visibility=Shown(page is not (Page.Games or Page.Portable));
        if (page == Page.Zip) Basic.IsChecked = true;
        RefreshPageText();
    }

    // Changing language keeps the current step, package choice, feedback and scroll position.
    private void RefreshPageText()
    {
        Back.Content=page switch {Page.Method=>vm.L["GuidedChangeGame"],Page.Custom=>vm.L["GuidedBackInstall"],_=>vm.L["GuidedBackOptions"]};
        Heading.Text=page==Page.Games?vm.L["GuidedGames"]:vm.GameName;
        Hint.Text=page switch {
            Page.Games=>vm.L["GuidedGamesHint"],
            Page.Method=>vm.L["GuidedMethod"],
            Page.Install=>vm.L["GuidedAutomatic"],
            Page.Custom=>vm.L["GuidedCustomStep"],
            Page.Zip=>vm.L["GuidedZip"],
            _=>kit?.Full==true?vm.L["GuidedPrepareFull"]:vm.L["GuidedPrepareBasic"]};
        if(page==Page.Install)
        {
            var martha=vm.GameId==MarthaRuntime.GameId;
            var crisol=vm.GameId==CrisolRuntime.GameId;
            var kf3=vm.GameId==Kf3Runtime.GameId;
            CustomCard.Visibility=Shown(!martha&&!crisol&&!kf3);
            MarthaLaunch.Visibility=Shown(martha||crisol||kf3);
            SteamOptions.Visibility=Shown(!kf3);
            LaunchHint.Text=kf3
                ? vm.L["GuidedKf3Launch"]
                : crisol
                ? vm.L["GuidedCrisolLaunch"]
                : vm.L["GuidedMarthaLaunch"];
            MarthaArguments.Text=crisol?CrisolRuntime.SteamLaunchOptions(vm.GameRoot.Length>0?vm.GameRoot:@"C:\Crisol Theater of Idols"):MarthaRuntime.LaunchOptions;
            QuickDescription.Text=martha
                ? vm.L["GuidedMarthaQuick"]
                : kf3 ? vm.L["GuidedKf3Quick"]
                : crisol ? vm.L["GuidedCrisolQuick"]
                : vm.L["GuidedQuickHint"];
        }
        if(page==Page.Custom)
        {
            var extras=vm.Modules.Where(m=>!m.Manifest.Required && !(vm.GameId=="darkness2" && m.Manifest.Id=="darkness-menu")).ToList();
            Extras.ItemsSource=extras;
            NoExtras.Visibility=Shown(extras.Count==0 && vm.GameId!="darkness2");
        }
        if(page==Page.Zip)
        {
            FullCard.Visibility=Shown(vm.HasFullPackage);
            FullDetail.Text=vm.IsSingularity?vm.L["GuidedSingularityFull"]: vm.L["GuidedFullHint"];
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
    private void UpdateDownloadLabel()=>Download.Content=Full.IsChecked==true?vm.L["GuidedDownloadFull"]:vm.L["GuidedDownloadBasic"];
    private void PackageChanged(object sender,RoutedEventArgs e){if(Download!=null)UpdateDownloadLabel();}
    private async void Browse_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title=vm.L["GuidedPickGame"]};
        if(dialog.ShowDialog(this)==true){vm.GameRoot=dialog.FolderName;await vm.Run(vm.Validate);if(vm.DetectionStatus.Length==0)Feedback.Visibility=Visibility.Visible;}
    }
    private async Task Install(bool basic)
    {
        if(basic)vm.SelectPackage(false);
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(async ct=>{await vm.Review(ct);await vm.Execute(ct,vm.NeedsRepair);await vm.AfterInstall(ct);});
        vm.RefreshUpdateStatus();
    }
    private async void MarthaLaunch_Click(object sender,RoutedEventArgs e)
    {
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(_=>{vm.Launch();return Task.CompletedTask;});
    }
    private async void ModUpdate_Click(object sender,RoutedEventArgs e)
    {
        if(page!=Page.Install || vm.Busy || !vm.RestoreUpdateChoices())return;
        await Install(false);
    }
    private async void Quick_Click(object sender,RoutedEventArgs e)=>await Install(true);
    private async void InstallCustom_Click(object sender,RoutedEventArgs e)=>await Install(false);
    private async void Download_Click(object sender,RoutedEventArgs e)
    {
        bool full=Full.IsChecked==true;
        var dialog=new SaveFileDialog{Title=vm.L["GuidedSaveZip"],Filter=vm.L["GuidedZipFilter"],FileName=$"{vm.GameId}-VR-{(full?"Full-Offline":"Basic")}.zip"};
        if(dialog.ShowDialog(this)!=true)return;
        Feedback.Visibility=Visibility.Visible;
        await vm.Run(ct=>vm.SaveManualZip(dialog.FileName,full,ct));
    }
    private async void Prepare_Click(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title=vm.L["GuidedPickOutput"]};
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
        vm.UiLanguage = InstallerLanguage.Load(vm.Home);
        await CheckForUpdates(20);
        Navigate(Page.Games);
    }
}
