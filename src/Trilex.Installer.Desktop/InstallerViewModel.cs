using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using Trilex.Installer.Core;

namespace Trilex.Installer.Desktop;
public sealed record LanguageOption(string Id,string Name);
public sealed class ModuleViewModel(ModuleManifest manifest,Localization l) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public ModuleManifest Manifest=>manifest;
    private bool selected=manifest.Required;
    public bool Selected {get=>selected;set{if(selected==value)return;selected=value;PropertyChanged?.Invoke(this,new(nameof(Selected)));}}
    public bool Selectable=>manifest.State=="stable"&&!manifest.Required;
    public string Name=>manifest.Label(l.Language);
    public string Badge=>manifest.State!="stable"?l["Unavailable"]:manifest.Required?l["Required"]:l["Ready"];
    public string Detail=>manifest.State=="stable"?$"v{manifest.Version} · {manifest.DownloadBytes/1048576.0:F1} MB · {string.Join(", ",manifest.Dependencies)}":manifest.ReasonFor(l.Language);
}
public sealed partial class InstallerViewModel : INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Changed([CallerMemberName]string? name=null)=>PropertyChanged?.Invoke(this,new(name));
    public Localization L{get;}=new();
    public List<LanguageOption> Languages{get;}=[new("en","English"),new("pl","Polski")];
    public ObservableCollection<ModuleViewModel> Modules{get;}=[];
    public string Home{get;}
    private readonly HttpClient http;
    private readonly CatalogService catalogs;
    private readonly TransactionInstaller installer;
    private static IGameAdapter? AdapterFor(string id) => id switch {"singularity"=>new SingularityGameAdapter(),"darkness2"=>new Darkness2GameAdapter(),"wonderlands"=>new WonderlandsGameAdapter(),"rapture"=>new RaptureGameAdapter(),Borderlands3Runtime.GameId=>new Borderlands3GameAdapter(),PreSequelRuntime.GameId=>new PreSequelGameAdapter(),Trepang2Runtime.GameId=>new Trepang2GameAdapter(),MarthaRuntime.GameId=>new MarthaGameAdapter(),CrisolRuntime.GameId=>new CrisolGameAdapter(),Kf3Runtime.GameId=>new Kf3GameAdapter(),_=>null};
    private IGameAdapter adapter=>AdapterFor(gameId)??throw new InvalidOperationException("Unsupported game: "+gameId);
    private Catalog catalog;
    private string gameId="singularity";
    private GameManifest Game=>catalog.Games.Single(x=>x.Id==gameId);
    public bool IsSingularity=>gameId=="singularity";
    public bool IsWonderlands=>gameId=="wonderlands";
    public bool IsRapture=>gameId=="rapture";
    private bool HasStoreProfiles=>Game.BuildProfiles is {Count:>0} && (IsWonderlands||gameId==Borderlands3Runtime.GameId);
    public Visibility WonderlandsOptions=>IsWonderlands||HasStoreProfiles?Visibility.Visible:Visibility.Collapsed;
    public Visibility EpicPackageNoteVisibility=>WonderlandsOptions==Visibility.Visible&&EpicVersion?Visibility.Visible:Visibility.Collapsed;
    public string EpicPackageNote=>L[IsWonderlands?"EpicPackageNote":"Borderlands3EpicPackageNote"];
    private bool detectedEpic;
    private bool? epicOverride;
    public bool EpicVersion {get=>epicOverride??detectedEpic;set{epicOverride=value;Invalidate();Changed();Changed(nameof(EpicPackageNoteVisibility));}}
    private void DetectStoreVersion() {
        detectedEpic=(IsWonderlands||HasStoreProfiles)&&location?.ExeHash is not null&&(IsWonderlands||location.Compatible)&&
            (location.Source=="Epic Games manifest"||GameBuildRouting.DetectProfile(Game,location)?.Id=="epic");
        Changed(nameof(EpicVersion));Changed(nameof(EpicPackageNoteVisibility));
    }

    private bool manualExport;
    public bool ManualExport {get=>manualExport;set{if(Busy||manualExport==value)return;manualExport=value;Invalidate();RefreshActions();Changed();Changed(nameof(InstallActionLabel));Changed(nameof(ManualActionVisibility));}}
    public Visibility ManualActionVisibility=>ManualExport?Visibility.Visible:Visibility.Collapsed;
    public string ExportParent {get;set;}="";
    public string InstallActionLabel=>L[ManualExport?"ExportAction":"Download"];
    private bool hdTextures;
    public bool HdTextures {get=>hdTextures;set{if(Busy||hdTextures==value)return;hdTextures=value;Invalidate();Changed();}}
    public Visibility DarknessOptions=>gameId=="darkness2"?Visibility.Visible:Visibility.Collapsed;
    public Visibility SingularityOptions=>IsSingularity?Visibility.Visible:Visibility.Collapsed;
    public void SelectGame(string id)
    {
        if(Busy||id==gameId||!catalog.Games.Any(x=>x.Id==id))return;
        gameId=id;HdTextures=false; GameRoot=""; DetectionStatus=Game.State=="coming_soon"?L["Blocked"]:""; Modules.Clear();
        needsRepair=false;readyToPlay=false;RefreshModules();RefreshActions(); Changed(nameof(SingularityOptions));Changed(nameof(DarknessOptions));Changed(nameof(LaunchLabel));Changed(nameof(IsWonderlands));Changed(nameof(WonderlandsOptions));Changed(nameof(EpicPackageNoteVisibility));Changed(nameof(EpicPackageNote));
    }
    private GameLocation? location;
    private InstallPlan? plan;
    private CancellationTokenSource? cancellation;
    private string ui="en",text="en",voice="en",root="",activity="",detection="",review="",trust="";
    private bool busy,offline,showReview;
    private double percent;
    public string UiLanguage
    {
        get=>ui;
        set
        {
            if(Busy||value==ui||value is not("en"or"pl"))return;
            var statusKey=new[]{"Blocked","NoGame","Compatible","UnverifiedBuild","Wrong"}
                .FirstOrDefault(key=>DetectionStatus==L[key]||DetectionStatus.StartsWith(L[key]+" ",StringComparison.Ordinal));
            var detail=statusKey is null?"":DetectionStatus[L[statusKey].Length..];
            ui=value;
            L.Set(value);
            if(statusKey is not null) DetectionStatus=L[statusKey]+detail;
            RefreshModules();Changed();RefreshActions();Changed(nameof(SelectionSummary));
            Changed(nameof(LaunchLabel));Changed(nameof(InstallActionLabel));Activity=L["Initial"];RefreshPsvr2Status();
            try{InstallerLanguage.Save(Home,ui);}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException)
            {Activity=ui=="pl"?"Nie udało się zapisać języka.":"Could not save your language choice.";}
        }
    }
    public string TextLanguage{get=>text;set{if(value is not("en"or"pl"))return;text=value;SyncLanguageModule("polish-text",value=="pl");Invalidate();Changed();SavePreferences();}}
    public string VoiceLanguage{get=>voice;set{if(value is not("en"or"pl"))return;voice=value;SyncLanguageModule("polish-dubbing",value=="pl");Invalidate();Changed();SavePreferences();}}
    public string GameRoot{get=>root;set{
        if(!portableKit&&!Paths.Same(root,value)&&!IsSingularity){
            try{hdTextures=!string.IsNullOrWhiteSpace(value)&&installer.Receipt(value)?.Choices.SelectedModules.Contains("hd-textures")==true;}
            catch(Exception e)when(e is IOException or ArgumentException or InvalidDataException or UnauthorizedAccessException or JsonException){hdTextures=false;}
            Changed(nameof(HdTextures));
        }
        if(!Paths.Same(root,value)){epicOverride=null;detectedEpic=false;Changed(nameof(EpicVersion));Changed(nameof(EpicPackageNoteVisibility));}
        root=value;location=null;needsRepair=false;Invalidate();Changed();RefreshActions();}}
    public string Activity{get=>activity;private set{activity=value;Changed();}}
    private string workDetail="";
    public string WorkDetail{get=>workDetail;private set{workDetail=value;Changed();}}
    public string DetectionStatus{get=>detection;private set{detection=value;Changed();}}
    public string ReviewText{get=>review;private set{review=value;Changed();}}
    public string TrustStatus{get=>trust;private set{trust=value;Changed();}}
    private string psvr2Status="";
    public string Psvr2Status{get=>psvr2Status;private set{psvr2Status=value;Changed();}}
    public bool Offline{get=>offline;set{offline=value;Changed();}}
    public bool Busy{get=>busy;private set{busy=value;Changed();Changed(nameof(NotBusy));Changed(nameof(CanManage));Changed(nameof(CanLaunch));Changed(nameof(CanInstall));ChangedStartGame();}}
    public bool NotBusy=>!Busy;
    public bool CanInstall=>plan is not null&&!Busy;
    public bool CanManage{get{if(Busy||string.IsNullOrWhiteSpace(root))return false;try{return installer.Receipt(root)?.GameId==gameId;}catch(Exception e)when(e is ArgumentException or IOException or InvalidDataException or JsonException or UnauthorizedAccessException){return false;}}}
    public bool CanLaunch=>CanManage&&GameLauncher.CanLaunch(Game,location,installer.Receipt(root));
    public string LaunchLabel=>L["LaunchGame"];
    // The guided window has one button beside the progress bar: Cancel, and once an
    // installation is finished or the game was started from here, Start game.
    private bool readyToPlay;
    public Visibility StartGameVisibility=>readyToPlay&&CanLaunch?Visibility.Visible:Visibility.Collapsed;
    public Visibility CancelVisibility=>StartGameVisibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
    private void ChangedStartGame(){Changed(nameof(StartGameVisibility));Changed(nameof(CancelVisibility));}
    public Visibility ReviewVisibility=>showReview?Visibility.Visible:Visibility.Collapsed;
    public double Percent{get=>percent;private set{percent=value;Changed();}}
    public InstallerViewModel(bool portable=false,HttpClient? http=null)
    {
        this.http=http??CatalogService.CreateHttpClient();
        Home=Environment.GetEnvironmentVariable("TRILEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Trilex","ModInstaller");
        Directory.CreateDirectory(Home);
        var assembly=Assembly.GetExecutingAssembly();
        string Resource(string suffix){using var stream=assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(x=>x.EndsWith(suffix,StringComparison.Ordinal)))!;using var reader=new StreamReader(stream);return reader.ReadToEnd();}
        catalogs=new(this.http,Resource("trusted-publisher.pem"));
        // Authenticated expired metadata may populate recovery UI; Review/Execute still refuse installation.
        catalog=catalogs.Verify(System.Text.Encoding.UTF8.GetBytes(Resource("bootstrap.json")),DateTimeOffset.MinValue);
        catalogEnvelope=catalogs.LastVerifiedEnvelope!;
        if(!portable && File.Exists(Path.Combine(Home,"catalog.signed.json")))
        {
            try{var cached=catalogs.Verify(File.ReadAllBytes(Path.Combine(Home,"catalog.signed.json")));if(!Version.TryParse(catalog.Version,out var embeddedVersion)||!Version.TryParse(cached.Version,out var cachedVersion)||cachedVersion>=embeddedVersion){catalog=cached;catalogEnvelope=catalogs.LastVerifiedEnvelope!;}}catch(Exception e)when(e is IOException or InvalidDataException or CryptographicException or JsonException){Log("Cached catalog refused: "+e.Message);}
        }
        // A complete portable bundle carries its signed catalog beside the EXE.
        // Invalid sidecars fail visibly; never silently fall back to a different release.
        var bundled=portable ? catalogs.Verify(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"catalog.signed.json")),DateTimeOffset.MinValue) : BundleSource.CatalogAt(AppContext.BaseDirectory,catalogs);
        if(bundled is not null && (portable || catalog.ExpiresUtc<=DateTimeOffset.UtcNow ||
            !Version.TryParse(catalog.Version,out var selected) || !Version.TryParse(bundled.Version,out var adjacent) ||
            adjacent>=selected)){catalog=bundled;catalogEnvelope=catalogs.LastVerifiedEnvelope!;}
        portableKit=portable;offline=portable;
        ui=InstallerLanguage.Load(Home);
        installer=new(Path.Combine(Home,"installations"),new WindowsProcessGuard());
        if(!portableKit && File.Exists(Path.Combine(Home,"preferences.json")))
        {
            try{var saved=Json.Read<Dictionary<string,string>>(Path.Combine(Home,"preferences.json"));text=saved.GetValueOrDefault("text","en");voice=saved.GetValueOrDefault("voice","en");}catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException){Log(e.Message);}
        }
        L.Set(ui);RefreshModules();RefreshPsvr2Status();Activity=catalog.ExpiresUtc<=DateTimeOffset.UtcNow?"Catalog expired. Update catalog before installation; recovery remains available.":L["Initial"];TrustStatus=L["Trust"]+" · catalog "+catalog.Version;
    }
    private void SavePreferences(){if(portableKit||string.IsNullOrEmpty(Home))return;Json.Write(Path.Combine(Home,"preferences.json"),new Dictionary<string,string>{{"ui",ui},{"text",text},{"voice",voice}});}
    public void SelectAcceptedPreset()
    {
        if(!Modules.Any(m=>m.Manifest.Id=="portable-settings"&&m.Manifest.State=="stable"))throw new InvalidOperationException("The complete V7 catalog is not loaded");
        TextLanguage="pl";VoiceLanguage="pl";
        foreach(var module in Modules.Where(m=>m.Manifest.State=="stable"))module.Selected=true;
        Invalidate();Activity=L["ReviewHint"];
    }
    private void SyncLanguageModule(string id,bool selected){var module=Modules.SingleOrDefault(m=>m.Manifest.Id==id);if(module?.Selectable==true)module.Selected=selected;}
    private void RefreshModules()
    {
        var previousIds=Modules.Select(x=>x.Manifest.Id).ToHashSet();
        var selected=Modules.Where(x=>x.Selected).Select(x=>x.Manifest.Id).ToHashSet();Modules.Clear();
        foreach(var module in Game.Modules)
        {
            var vm=new ModuleViewModel(module,L);
            if(vm.Selectable)vm.Selected=module.Id switch{"polish-text"=>IsSingularity?text=="pl":selected.Contains(module.Id),"polish-dubbing"=>voice=="pl","darkness-menu" or "darkness-assets"=>!previousIds.Contains(module.Id)||selected.Contains(module.Id),_=>selected.Contains(module.Id)};
            vm.PropertyChanged+=(s,e)=>{if(e.PropertyName==nameof(ModuleViewModel.Selected)){if(IsSingularity&&module.Id=="polish-text"){TextLanguage=vm.Selected?"pl":"en";if(!vm.Selected)VoiceLanguage="en";}if(module.Id=="polish-dubbing"){VoiceLanguage=vm.Selected?"pl":"en";if(vm.Selected && IsSingularity)TextLanguage="pl";}}Invalidate();};
            Modules.Add(vm);
        }
    }
    public string SelectionSummary => string.Join("\n", new[]{"Basic VR"}.Concat(Modules.Where(m=>m.Selectable && m.Selected).Select(m=>m.Name)).Concat(hdTextures && gameId=="darkness2" ? new[]{ui=="pl"?"Tekstury HD":"HD textures"} : Array.Empty<string>()));
    private void Invalidate(){Changed(nameof(SelectionSummary));plan=null;showReview=false;Changed(nameof(CanInstall));Changed(nameof(ReviewVisibility));}
    private void Log(string message)=>File.AppendAllText(Path.Combine(Home,"installer.log"),DateTimeOffset.Now.ToString("o")+" "+message.Replace(Home,"%INSTALLER_DATA%",StringComparison.OrdinalIgnoreCase).Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"%USERPROFILE%",StringComparison.OrdinalIgnoreCase)+Environment.NewLine);
    public async Task Run(Func<CancellationToken,Task> action)
    {
        if(Busy)return;Busy=true;cancellation=new();Percent=0;
        try{await action(cancellation.Token);}
        catch(OperationCanceledException){Activity=L["Cancelled"];Log("Cancelled");}
        catch(Exception e){Activity=L["Error"]+": "+e.Message;Log(e.GetType().Name+": "+e.Message);}
        finally{Busy=false;WorkDetail="";cancellation.Dispose();cancellation=null;}
    }
    public void Cancel()=>cancellation?.Cancel();

    public static Version InstallerVersion{get;}=Assembly.GetExecutingAssembly().GetName().Version is Version v?new(v.Major,v.Minor,Math.Max(v.Build,0)):new(0,0,0);
    public string InstallerVersionText=>InstallerVersion.ToString(3);
    private readonly Dictionary<string,string> tiles=new();
    public string SingularityTile=>tiles.GetValueOrDefault("singularity","");
    public string DarknessTile=>tiles.GetValueOrDefault("darkness2","");
    public string WonderlandsTile=>tiles.GetValueOrDefault("wonderlands","");
    public string Borderlands3Tile=>tiles.GetValueOrDefault(Borderlands3Runtime.GameId,"");
    public string RaptureTile=>tiles.GetValueOrDefault("rapture","");
    public string PreSequelTile=>tiles.GetValueOrDefault(PreSequelRuntime.GameId,"");
    public string MarthaTile=>tiles.GetValueOrDefault(MarthaRuntime.GameId,"");
    public string CrisolTile=>tiles.GetValueOrDefault(CrisolRuntime.GameId,"");
    public string Kf3Tile=>tiles.GetValueOrDefault(Kf3Runtime.GameId,"");
    public string Trepang2Tile=>tiles.GetValueOrDefault(Trepang2Runtime.GameId,"");
    private string installerUpdate="";private string? installerUpdatePage;
    public string InstallerUpdateText{get=>installerUpdate;private set{installerUpdate=value;Changed();Changed(nameof(InstallerUpdateVisibility));}}
    public Visibility InstallerUpdateVisibility=>installerUpdate.Length>0?Visibility.Visible:Visibility.Collapsed;
    public void OpenInstallerUpdate(){if(installerUpdatePage is not null)Process.Start(new ProcessStartInfo(installerUpdatePage){UseShellExecute=true});}
    private bool needsRepair;
    public bool NeedsRepair=>needsRepair&&!manualExport&&SafeReceipt(root)?.GameId==gameId;
    private string CatalogGameVersion(GameManifest game)=>game.Modules.FirstOrDefault(m=>m.Required)?.Version??catalog.Version;
    private static string V(string version)=>version.StartsWith('v')?version:"v"+version;
    private InstallReceipt? SafeReceipt(string path)
    {
        if(string.IsNullOrWhiteSpace(path))return null;
        try{return installer.Receipt(path);}catch(Exception e)when(e is ArgumentException or IOException or InvalidDataException or JsonException or UnauthorizedAccessException){return null;}
    }
    private static bool OffersUpdate(string installed,string latest)
    {
        if(string.Equals(installed,latest,StringComparison.OrdinalIgnoreCase))return false;
        static Version? Numeric(string value)
        {
            var part=value.TrimStart('v','V').Split('-')[0];
            return Version.TryParse(part.Contains('.')?part:part+".0",out var version)?version:null;
        }
        if(Numeric(installed) is {} local && Numeric(latest) is {} remote && local!=remote)
            return remote>local;
        var a=installed.Split('-').Last();
        var b=latest.Split('-').Last();
        return !(a.Length==8 && b.Length==8 && int.TryParse(a,out var x) && int.TryParse(b,out var y) && x>y);
    }
    private InstallReceipt? UpdateReceipt()
    {
        if(manualExport || portableKit || !catalog.Games.Any(g=>g.Id==gameId))return null;
        var receipt=SafeReceipt(root);
        return receipt?.GameId==gameId && OffersUpdate(receipt.Version,CatalogGameVersion(Game)) ? receipt : null;
    }
    // False until the online mod list was read, and again when the last try failed: only then can a mod be called up to date.
    private bool modListRead;
    private List<string> OutdatedMods()=>installer.Receipts()
        .SelectMany(r=>catalog.Games.Where(g=>g.Id==r.GameId&&OffersUpdate(r.Version,CatalogGameVersion(g))))
        .Select(g=>g.Name).Distinct().ToList();
    public Visibility ModUpdateVisibility=>UpdateReceipt() is null?Visibility.Collapsed:Visibility.Visible;
    public string ModVersionStatus {
        get {
            if(manualExport||portableKit||!catalog.Games.Any(g=>g.Id==gameId)||SafeReceipt(root) is not {} receipt||receipt.GameId!=gameId||UpdateReceipt()!=null)return "";
            if(needsRepair)return ui=="pl"?"Wymagana naprawa":"Repair required";
            return string.Format(L[modListRead?"ModCurrent":"ModUnchecked"],V(receipt.Version));
        }
    }
    public string ModUpdateLabel=>catalog.Games.Any(g=>g.Id==gameId)?L["UpdateMod"]+" "+V(CatalogGameVersion(Game)):"";
    public string PrimaryActionLabel=>NeedsRepair?L["ActionRepair"]:UpdateReceipt() is not null?L["UpdateSelected"]:L["InstallSelected"];
    internal bool RestoreUpdateChoices()
    {
        if(UpdateReceipt() is not {} receipt)return false;
        var c=receipt.Choices;
        foreach(var m in Modules.Where(m=>m.Selectable))m.Selected=c.SelectedModules.Contains(m.Manifest.Id);
        TextLanguage=c.TextLanguage;
        VoiceLanguage=c.VoiceLanguage;
        HdTextures=gameId=="darkness2" && c.SelectedModules.Contains("hd-textures");
        return true;
    }
    private void RefreshActions(){Changed(nameof(ModVersionStatus));Changed(nameof(ModUpdateVisibility));Changed(nameof(ModUpdateLabel));Changed(nameof(PrimaryActionLabel));Changed(nameof(CanManage));Changed(nameof(CanLaunch));ChangedStartGame();}

    private async Task RefreshLatestCatalog(CancellationToken ct)
    {
        var latest=await catalogs.FetchLatestAsync(ct);
        if(catalog.ExpiresUtc>DateTimeOffset.UtcNow&&Version.TryParse(catalog.Version,out var current)&&
           Version.TryParse(latest.Version,out var incoming)&&incoming<current)
        {
            Log("Kept newer verified catalog "+catalog.Version+" over online catalog "+latest.Version);
            return;
        }
        catalog=latest;catalogEnvelope=catalogs.LastVerifiedEnvelope!;
        Paths.AtomicBytes(Path.Combine(Home,"catalog.signed.json"),catalogs.LastVerifiedEnvelope!);
    }
    internal async Task RefreshGuidedLibrary(CancellationToken ct,int seconds=20)
    {
        modListRead=false;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
        // Several 1 MB catalogs: a 3 s limit was not enough, and the library then kept the shipped one.
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        try
        {
            await RefreshLatestCatalog(timeout.Token);
            modListRead=true;
            if(!catalog.Games.Any(g=>g.Id==gameId))gameId=catalog.Games.First().Id;
            RefreshModules();
        }
        catch(Exception e) when(!ct.IsCancellationRequested && e is (HttpRequestException or IOException or InvalidDataException or CryptographicException or JsonException or InvalidOperationException or KeyNotFoundException or OperationCanceledException))
        {
            Log("Using local catalog: "+e.Message);
        }
        RefreshActions();
    }
    public async Task Startup(CancellationToken ct)
    {
        try
        {
            await RefreshLatestCatalog(ct);
            if(!catalog.Games.Any(x=>x.Id==gameId))gameId=catalog.Games[0].Id;
            RefreshModules();TrustStatus=L["Trust"]+" · catalog "+catalog.Version;
            var latest=CatalogService.ParseReleaseVersion(catalogs.LatestReleaseTag);
            installerUpdatePage=catalogs.LatestReleasePage;
            InstallerUpdateText=latest is not null&&latest>InstallerVersion&&installerUpdatePage is not null?string.Format(L["InstallerUpdate"],latest.ToString(3),InstallerVersionText):"";
            Log("Startup update check: catalog "+catalog.Version+", latest release "+catalogs.LatestReleaseTag);
        }
        catch(Exception e)when(e is HttpRequestException or IOException or InvalidDataException or CryptographicException or JsonException or InvalidOperationException or KeyNotFoundException or TaskCanceledException)
        {
            if(ct.IsCancellationRequested)throw;
            Log("Startup update check skipped: "+e.Message);TrustStatus=L["Trust"]+" · catalog "+catalog.Version+" · "+L["OfflineNote"];
        }
        Activity=L["Initial"];
        RefreshPsvr2Status();
        await ScanLibrary(ct);
        if(string.IsNullOrWhiteSpace(root)&&Game.State!="coming_soon")await Detect(ct);
        else await AutoVerify(ct);
    }
    private async Task ScanLibrary(CancellationToken ct)
    {
        foreach(var game in catalog.Games)
        {
            var scan=AdapterFor(game.Id);
            if(scan is null||game.State=="coming_soon"){tiles[game.Id]=L["TileSoon"];continue;}
            var latest=CatalogGameVersion(game);string tile;
            try
            {
                var found=await Task.Run(()=>scan.Detect(SteamRoots.Discover(),game).ToList(),ct);
                var receipt=found.Select(x=>SafeReceipt(x.Root)).FirstOrDefault(r=>r?.GameId==game.Id);
                tile=found.Count==0?L["TileNoGame"]:receipt is null?L["TileNotInstalled"]+" · "+V(latest):
                    !OffersUpdate(receipt.Version,latest)?"✓ "+V(receipt.Version):"⬆ "+V(receipt.Version)+" → "+V(latest);
            }
            catch(Exception e)when(e is IOException or UnauthorizedAccessException or InvalidDataException){Log("Library scan "+game.Id+": "+e.Message);tile=V(latest);}
            tiles[game.Id]=tile;
        }
        Changed(nameof(SingularityTile));Changed(nameof(DarknessTile));Changed(nameof(WonderlandsTile));Changed(nameof(RaptureTile));Changed(nameof(Borderlands3Tile));Changed(nameof(PreSequelTile));Changed(nameof(Trepang2Tile));Changed(nameof(MarthaTile));Changed(nameof(CrisolTile));Changed(nameof(Kf3Tile));
    }
    private async Task AutoVerify(CancellationToken ct)
    {
        needsRepair=false;
        bool interrupted;
        try{interrupted=!string.IsNullOrWhiteSpace(root)&&installer.NeedsRecovery(root);}
        catch(Exception e)when(e is ArgumentException or IOException or InvalidDataException or JsonException or UnauthorizedAccessException){interrupted=false;Log("Recovery check failed: "+e.Message);}
        if(interrupted)
        {
            try{await Task.Run(()=>installer.Recover(root),ct);Log("Interrupted installation rolled back automatically: "+root);Activity=L["AutoRecovered"];}
            catch(Exception e)when(e is IOException or InvalidOperationException or UnauthorizedAccessException or InvalidDataException){Log("Automatic recovery deferred: "+e.Message);Activity=L["RecoveryDeferred"]+"\n"+e.Message;}
        }
        if(SafeReceipt(root)?.GameId==gameId)
        {
            var failures=await Task.Run(()=>installer.Verify(root),ct);needsRepair=failures.Count>0;
            RefreshActions();if(needsRepair)Log("Automatic verification found damaged files: "+string.Join(", ",failures));
        }
        RefreshActions();
    }
    public async Task PrimaryAction(CancellationToken ct)
    {
        SetManualExport(false);
        if(needsRepair&&SafeReceipt(root)?.GameId==gameId){await Execute(ct,true);await AutoVerify(ct);await ScanLibrary(ct);return;}
        await Review(ct);
        await Execute(ct,NeedsRepair);
        await AfterInstall(ct);
    }
    public async Task ManualInstall(CancellationToken ct){SetManualExport(true);await Review(ct);}
    private void SetManualExport(bool value){if(manualExport==value)return;manualExport=value;Invalidate();Changed(nameof(ManualExport));Changed(nameof(InstallActionLabel));Changed(nameof(ManualActionVisibility));}
    public async Task AfterInstall(CancellationToken ct)
    {
        if(manualExport)return;
        // Execute already verified the full receipt. Refresh only this title.
        needsRepair=false;RefreshActions();
        Log("Controller setup started");
        await ConfigurePsvr2(ct);
        Log("Controller setup finished");
        // Answering "No" to PSVR2 changes nothing on screen and the library scan takes a while:
        // say what is happening, then say clearly that the installation is over.
        var summary=Activity;
        Activity=summary+"\n"+L["Finishing"];
        tiles[gameId]="✓ "+V(SafeReceipt(root)?.Version??CatalogGameVersion(Game));
        Changed(string.Empty);
        Log("Showing completion dialog");
        MessageBox.Show(Application.Current.MainWindow,L["Finished"]+"\n\n"+Finish(summary),"Trilex Mod Installer",MessageBoxButton.OK,MessageBoxImage.Information);
    }
    internal string Finish(string summary)
    {
        var next=gameId==MarthaRuntime.GameId ? L["FinishedMartha"] : gameId==CrisolRuntime.GameId ? L["FinishedCrisol"] : gameId==Kf3Runtime.GameId ? L["FinishedKf3"] : L["FinishedNext"]+(gameId==PreSequelRuntime.GameId?"\n"+L["FinishedPreSequel"]:gameId==Trepang2Runtime.GameId?"\n"+L["FinishedTrepang2"]:"");
        Activity=L["Finished"]+" "+next.Replace("\n"," ")+"\n"+summary;
        Log("Installation finished");
        readyToPlay=true;
        return next;
    }
    public async Task ConfigurePsvr2(CancellationToken ct) => await Psvr2Action(ct, (status, clients) => Psvr2ToolkitSetup.Offer(http, Home, ui=="pl", Offline, status, clients, ct));
    public async Task CalibratePsvr2(CancellationToken ct) => await Psvr2Action(ct, (status, clients) => Psvr2ToolkitSetup.Calibrate(http, Home, ui=="pl", Offline, status, clients, ct));
    public Task LocatePsvr2(CancellationToken ct) => Psvr2Action(ct, (status, clients) => { Psvr2ToolkitSetup.Locate(ui=="pl", status, clients); return Task.CompletedTask; });
    private async Task Psvr2Action(CancellationToken ct, Func<Action<string>, Action, Task> action)
    {
        var previous=Activity;
        try { await action(message=>{Activity=previous+"\n"+message;Log(message);},
            ()=>{Psvr2ClientSetup.Install();Log("Optional PSVR2 per-user clients verified; no driver changes.");}); }
        catch(OperationCanceledException){Activity=previous+"\n"+(ui=="pl"?"Konfiguracja PSVR2 anulowana.":"PSVR2 setup cancelled.");}
        catch(Exception e)
        {
            Log("PSVR2 Toolkit setup: "+e);
            Activity=previous+"\nPSVR2 Toolkit: "+e.Message;
            MessageBox.Show(Application.Current.MainWindow,(ui=="pl"?"Konfiguracja PSVR2 Toolkit nie została zakończona. Instalacja moda gry pozostaje bez zmian. Możesz ponowić przyciskiem PSVR2 Toolkit albo kalibracji oczu.\n\n":"PSVR2 Toolkit setup did not finish. The game mod installation is unchanged. Retry with the PSVR2 Toolkit or eye-calibration button.\n\n")+e.Message,"PSVR2 Toolkit",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
        finally { RefreshPsvr2Status(); }
    }
    private int psvr2Checks;
    public async void RefreshPsvr2Status()
    {
        var check=++psvr2Checks;
        string status;
        try
        {
            var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var (sight,version)=await Task.Run(()=>(Psvr2Toolkit.Inspect(SteamRoots.Discover(),local),Psvr2Toolkit.ReadVersion(SteamRoots.Discover(),local)));
            status=Psvr2Text(sight,version);
        }
        catch(Exception e){status="PSVR2 Toolkit: "+e.Message;}
        if(check==psvr2Checks)Psvr2Status=status;
    }
    internal string Psvr2Text(ToolkitSight sight,ToolkitVersion version)
    {
        var pl=ui=="pl";
        // The files decide: 0.2.1 has no separate CAPI file, and a Steam update can put Sony's driver back beside Toolkit leftovers.
        var active=version.State==ToolkitState.Installed||sight.DriverInstalled&&version.State!=ToolkitState.NotInstalled;
        return (active && sight.AppRoot is not null && sight.LoaderPath is not null
            ? (pl?"PSVR2 Toolkit: odnaleziony. Mody biorą loader z ":"PSVR2 Toolkit: found. Mods load ")+sight.LoaderPath
            : active
            ? (pl?"PSVR2 Toolkit: sterownik włączony, loader dla modów nieodnaleziony. Wskaż go albo zainstaluj klientów.":"PSVR2 Toolkit: driver is active, the mod loader was not found. Locate it or install the clients.")
            : sight.AppRoot is not null
            ? (pl?"PSVR2 Toolkit: aplikacja PlayStation VR2 jest, sterownik Toolkit nie jest włączony.":"PSVR2 Toolkit: PlayStation VR2 App found, Toolkit driver is not active.")
            : (pl?"PSVR2 Toolkit: nieodnaleziony. Wskaż folder PlayStation VR2 App albo zainstaluj sterownik.":"PSVR2 Toolkit: not found. Locate the PlayStation VR2 App folder or install the driver."))
            +(active||version.State==ToolkitState.Error?(pl?"\nSterownik: ":"\nDriver: ")+L.Toolkit(version):"");
    }
    public async Task Detect(CancellationToken ct)
    {
        var locations=await Task.Run(()=>adapter.Detect(SteamRoots.Discover(),Game).ToList(),ct);
        var requested=epicOverride;
        var preferred=gameId==Borderlands3Runtime.GameId&&HasStoreProfiles&&requested.HasValue
            ? locations.Where(x=>x.Compatible&&(x.Source=="Epic Games manifest")==requested.Value)
            : locations.Where(x=>x.Compatible);
        var best=preferred.FirstOrDefault()??locations.FirstOrDefault(x=>x.Compatible)??locations.FirstOrDefault();
        if(best is null){DetectionStatus=L["NoGame"];return;}GameRoot=best.Root;location=best;DetectStoreVersion();DetectionStatus=L[best.Compatible?"Compatible":ExecutableCompatibility.CanTry(Game,best)?"UnverifiedBuild":"Wrong"];if(!ManualExport)await AutoVerify(ct);
    }
    public async Task Validate(CancellationToken ct)
    {
        location=await Task.Run(()=>adapter.Validate(root,Game),ct);DetectStoreVersion();DetectionStatus=L[location.Compatible?"Compatible":ExecutableCompatibility.CanTry(Game,location)?"UnverifiedBuild":"Wrong"]+(location.Compatible?"":" "+location.Detail);if(!ManualExport)await AutoVerify(ct);
    }
    public async Task Review(CancellationToken ct)
    {
        Invalidate();readyToPlay=false;
        if(!portableKit && catalog.ExpiresUtc<=DateTimeOffset.UtcNow)throw new InvalidDataException("Catalog expired; fetch a current signed catalog");
        await Validate(ct);
        ExecutableConsent? consent=null;
        if(location?.Compatible!=true&&location is not null&&ExecutableCompatibility.CanTry(Game,location))
        {
            ct.ThrowIfCancellationRequested();
            // Hash mismatches alone (Steam patches, regional builds) have not broken real installs;
            // only a failed renderer signature scan still asks the user.
            var scan=Game.Id=="darkness2"?await ScanDarknessBuild(location,ct):(AllMatched:true,Detail:"");
            if(scan.AllMatched)Log("Unknown executable fingerprint; installation allowed, VR runtime not tested. SHA256="+location.ExeHash);
            else
            {
                var accepted=MessageBox.Show(Application.Current.MainWindow,UnverifiedExecutableText(location)+scan.Detail,L["UnverifiedTitle"],MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
                Log((accepted?"USER ACCEPTED":"USER DECLINED")+" unverified executable: "+location.Root+" SHA256="+location.ExeHash);
                if(!accepted)throw new OperationCanceledException(ct);
            }
            consent=new(location.Root,location.ExeHash!);
        }
        var prerequisites=IsWonderlands||IsRapture||gameId==Borderlands3Runtime.GameId||gameId==Trepang2Runtime.GameId||gameId==MarthaRuntime.GameId||gameId==CrisolRuntime.GameId||gameId==Kf3Runtime.GameId||ManualExport?new PrerequisiteResult(true,"Bundled static-CRT proxy; target prerequisites documented in README"):WindowsPrerequisites.Inspect(gameId==PreSequelRuntime.GameId?["msvcp140_2.dll"]:[]);
        if(!prerequisites.Present)throw new InvalidOperationException(prerequisites.Detail+"\nMicrosoft Visual C++ v14 x86: "+WindowsPrerequisites.VisualCppX86Url+(ui=="pl"?"\nZainstaluj wymagany pakiet Microsoft i ponów sprawdzanie.":"\nInstall the Microsoft prerequisite, then review again."));
        var selected=Modules.Where(x=>x.Selected).Select(x=>x.Manifest.Id).ToList();
        var choices=new InstallChoices(IsSingularity?text:selected.Contains("polish-text")?"pl":"en",IsSingularity?voice:"en",ui,selected);
        var reviewed=PlanBuilder.Build(Game,location!,choices,consent,HasStoreProfiles?(EpicVersion?"epic":"steam"):null);
        if(!IsSingularity)
        {
            var receipt=installer.Receipt(reviewed.Root);
            string? Original(PackageFile file)
            {
                var path=file.SourcePath??file.Path;
                var owned=receipt?.Files.SingleOrDefault(f=>Paths.Same(f.Path,path));
                return owned is null?Paths.HashOrNull(Paths.Safe(reviewed.Root,path)):owned.OriginalHash;
            }
            // Missing sources cannot be reconstructed. Existing different sources can be
            // tried after explicit consent bound to their actual hashes; keep pairs together.
            while(true)
            {
                var incompatible=reviewed.Modules.FirstOrDefault(m=>!m.Required&&m.Files.Any(f=>f.Kind=="recipe"&&
                    !Paths.Same(Original(f),f.SourceSha256??f.BeforeSha256)&&!Paths.Same(Original(f),f.Sha256)));
                if(incompatible is null)break;
                var mismatches=incompatible.Files.Where(f=>f.Kind=="recipe"&&!Paths.Same(Original(f),f.SourceSha256??f.BeforeSha256)&&!Paths.Same(Original(f),f.Sha256)).ToList();
                var sources=mismatches.ToDictionary(f=>f.Path,f=>Original(f));
                var detail=incompatible.Label(ui)+"\n"+string.Join("\n",mismatches.Select(f=>f.Path+"\nSHA256: "+(sources[f.Path]??"MISSING")));
                if(sources.Values.All(hash=>hash is not null))
                {
                    if(!WarnDarkness(detail,L["TryDifferentSources"]))throw new OperationCanceledException(ct);
                    reviewed=reviewed with {Modules=reviewed.Modules.Select(m=>m.Id!=incompatible.Id?m:m with {
                        Files=m.Files.Select(f=>sources.TryGetValue(f.Path,out var hash)?DarknessRecipeConsent.Bind(reviewed.GameId,f,hash!):f).ToList()
                    }).ToList()};
                    foreach(var pair in sources)Log("USER ACCEPTED Darkness source replacement: "+pair.Key+" SHA256="+pair.Value);
                    continue;
                }
                if(!WarnDarkness(detail,L["SkipIncompatible"]))throw new OperationCanceledException(ct);
                choices=choices with {
                    TextLanguage=incompatible.Id=="polish-text"?"en":choices.TextLanguage,
                    SelectedModules=choices.SelectedModules.Where(id=>id!=incompatible.Id).ToList()
                };
                reviewed=PlanBuilder.Build(Game,location!,choices,consent,HasStoreProfiles?(EpicVersion?"epic":"steam"):null);
            }
            var modules=reviewed.Modules.Select(m=>m with {Files=m.Files.Select(f=>
            {
                if(ManualExport||f.Kind!="copy"||receipt?.Files.Any(x=>Paths.Same(x.Path,f.Path))==true)return f;
                var hash=Original(f);
                if(hash is null||Paths.Same(hash,f.Sha256)||Paths.Same(hash,f.BeforeSha256))return f;
                if(!WarnDarkness(f.Path+"\nSHA256: "+hash,L["ReplaceUnmanaged"]))throw new OperationCanceledException(ct);
                return f with {BeforeSha256=hash};
            }).ToList()}).ToList();
            reviewed=reviewed with {Modules=modules};
        }
        if(!ManualExport&&reviewed.Modules.SelectMany(m=>m.Files).Any(f=>Paths.Same(f.Path,"Binaries/SingularityPsvr2Bridge.exe")))
        {
            var triggerPrerequisite=WindowsPrerequisites.InspectTriggerHelper();
            if(!triggerPrerequisite.Present)throw new InvalidOperationException(triggerPrerequisite.Detail+"\nMicrosoft Visual C++ v14 x64: "+WindowsPrerequisites.VisualCppX64Url+(ui=="pl"?"\nZainstaluj wymagany pakiet Microsoft i ponów sprawdzanie.":"\nInstall the Microsoft prerequisite, then review again."));
        }
        plan=reviewed;
        ReviewText=$"{plan.Root}\n\nv{plan.Version} · {plan.DownloadBytes/1048576.0:F1} MB download · {plan.ExpandedBytes/1048576.0:F1} MB payload\nText: {choices.TextLanguage} / Voice: {choices.VoiceLanguage}\n\n"+string.Join("\n",plan.Modules.Select(x=>$"{x.Label(ui)} · {x.Version} · [{string.Join(", ",x.Dependencies)}]"));
        if(gameId=="darkness2"&&HdTextures)ReviewText+="\n\n"+L["HdTextureHint"];
        if(gameId=="darkness2")ReviewText+="\n\n"+(ui=="pl"?"Dłonie bez przedramion zostaną odtworzone lokalnie z plików gry (wszystkie poziomy szczegółowości, zamknięte nadgarstki).":"Closed-wrist hands without forearms will be reconstructed locally from game files, at every detail level.");
        ReviewText+="\n\n"+RuntimeStatus(plan.ExecutableConsent is not null)+"\nSHA256: "+plan.ExeSha256;
        if(LocalAudioTools.Required(plan.Modules))ReviewText+="\n\n"+(ui=="pl"?"Remaster audio: przetwarzanie lokalne z własnej kopii gry. Dodatkowy kodek FFmpeg 9.0.2 (GPLv3), około 109 MB z gyan.dev; bez pobierania nagrań.":"Audio remaster: generated locally from your own game. Additional FFmpeg 9.0.2 codec (GPLv3), approximately 109 MB from gyan.dev; no recording download.");
        if(LocalExtractorTools.Required(plan.Modules))ReviewText+="\n\n"+(ui=="pl"?"Zasoby Centuriona powstaną z własnej kopii gry. Pełny ZIP zawiera zweryfikowany UE Viewer w folderze tools; nie wymaga pobierania z gildor.org ani pobierania modeli gry.":"Centurion assets are generated from your own game. The complete ZIP includes a verified UE Viewer in its tools folder; no gildor.org download or game-model download is needed.");
        var fanContent=plan.Modules.Where(m=>!m.RightsVerified&&m.PublisherReview is not null).ToList();
        if(fanContent.Count>0)ReviewText+="\n\n"+(ui=="pl"?"Fanowskie dodatki zatwierdzone do paczki przez Trilexa. Prawa osób trzecich pozostają zastrzeżone; to nie jest potwierdzenie licencji ani poparcia wydawcy gry.":"Fan-made additions approved for this package by Trilex. Third-party rights remain reserved; this is not verification of licenses or endorsement by the game publisher.")+"\n"+string.Join("\n",fanContent.Select(m=>m.Label(ui)+": "+m.PublisherReview!.Notice));
        if(gameId==PreSequelRuntime.GameId&&!ManualExport)ReviewText+="\n\n"+(ui=="pl"?"Instalator ustawi w WillowEngine.ini gry rozdzielczość stereo 5008×2816 i wyłączy kilka efektów; odinstalowanie przywróci poprzednie wartości. Wymagany SteamVR.":"The installer sets the 5008×2816 stereo render size and turns off a few effects in the game's WillowEngine.ini; uninstalling restores the previous values. SteamVR is required.");
        if(gameId==Trepang2Runtime.GameId&&!ManualExport)ReviewText+="\n\n"+(ui=="pl"?"Uruchamiaj Trepang2 z parametrem -dx12 (opcja uruchamiania Steam lub przycisk Uruchom grę) przy włączonym SteamVR.":"Launch Trepang2 with -dx12 (Steam launch option or Run the game) with SteamVR running.");
        if(gameId==MarthaRuntime.GameId)ReviewText+="\n\n"+L["FinishedMartha"];
        if(gameId==CrisolRuntime.GameId)ReviewText+="\n\n"+L["FinishedCrisol"];
        if(gameId==Kf3Runtime.GameId)ReviewText+="\n\n"+L["RiskKf3"]+"\n\n"+L["FinishedKf3"];
        if(ManualExport)ReviewText+="\n\n"+L["ManualHint"];
        showReview=true;Changed(nameof(ReviewVisibility));Changed(nameof(CanInstall));Activity=L["ReviewHint"]; Log(ManualExport?"Manual export ready; awaiting destination confirmation":"Selection validated; ready to install");
    }
    public async Task Execute(CancellationToken ct,bool repair=false)
    {
        if(!portableKit && catalog.ExpiresUtc<=DateTimeOffset.UtcNow)throw new InvalidDataException("Catalog expired; review again");
        if(ManualExport&&repair)throw new InvalidOperationException("Switch off manual export to repair a managed installation");
        if(plan is null)await Review(ct);var chosen=plan!;
        var progress=BeginInstallProgress(chosen.Version);
        var incremental=!ManualExport&&!repair&&!portableKit;
        var reuse=incremental?await Task.Run(()=>installer.ReusableModules(chosen,ct),ct):new HashSet<string>();
        var needed=chosen.Modules.Where(m=>!reuse.Contains(m.Id)).ToList();
        if(incremental&&reuse.Count>0)WorkDetail=(ui=="pl"?"Zachowano moduły: ":"Reusing modules: ")+reuse.Count+" / "+chosen.Modules.Count;
        if(incremental)Log($"Incremental update: {reuse.Count} modules reused, {needed.Count} packages needed");
        if(LocalAudioTools.Required(needed))await LocalAudioTools.EnsureAsync(http,offline,progress,ct);
        if(LocalExtractorTools.Required(needed))await LocalExtractorTools.EnsureAsync(http,offline,progress,ct);
        var downloader=new PackageDownloader(http,Path.Combine(Home,"cache"));var packages=new Dictionary<string,string>();
        foreach(var module in needed)
        {
            try{packages[module.Id]=BundleSource.ArchiveAt(AppContext.BaseDirectory,module,chosen.GameId,Log)??(portableKit ? throw new FileNotFoundException("The offline ZIP is incomplete: "+module.Id) : await downloader.GetAsync(module,offline,progress,ct));}
            catch(Exception e) when(!portableKit&&chosen.GameId=="darkness2"&&!repair&&!module.Required&&
                (e is FileNotFoundException or HttpRequestException)&&!chosen.Modules.Any(m=>m.Dependencies.Contains(module.Id)))
            {
                if(!WarnDarkness(module.Label(ui)+"\n"+e.Message,L["SkipUnavailable"]))throw new OperationCanceledException(ct);
                chosen=chosen with {
                    Modules=chosen.Modules.Where(m=>m.Id!=module.Id).ToList(),
                    Choices=chosen.Choices with {
                        TextLanguage=module.Id=="polish-text"?"en":chosen.Choices.TextLanguage,
                        SelectedModules=chosen.Choices.SelectedModules.Where(id=>id!=module.Id).ToList()
                    }
                };
            }
        }
        string? textureWork=null,handsWork=null;
        try
        {
        if(chosen.GameId=="darkness2")
        {
            handsWork=Path.Combine(Home,"hands-work",Guid.NewGuid().ToString("N"));
            Activity=ui=="pl"?"Przygotowywanie dłoni VR z plików gry…":"Preparing VR hands from game files…";
            var hands=await Task.Run(()=>DarknessHandsInstall.PrepareAsync(chosen.Root,installer,handsWork,ct),ct);
            chosen=chosen with {Modules=[..chosen.Modules,hands.Module],Choices=chosen.Choices with {SelectedModules=[..chosen.Choices.SelectedModules,"hands-only"]}};
            packages[hands.Module.Id]=hands.Archive;
            Log("Closed-wrist hands prepared from owned game files; included in install/export transaction");
        }
        if(chosen.GameId=="darkness2"&&HdTextures)
        {
            if(offline && !portableKit)throw new IOException(L["TexturesOnline"]);
            textureWork=Path.Combine(Home,"texture-work",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(textureWork);
            Activity=L["TexturesDownloading"];
            var pngZip=Path.Combine(textureWork,"source.zip");
            try
            {
            if(portableKit){pngZip=Paths.Safe(AppContext.BaseDirectory,"tools/"+DarknessTextureDownload.FileName);await DarknessTextureDownload.ValidateArchiveAsync(pngZip,ct);}
            else await new DarknessTextureDownload(http).SaveAsync(pngZip,progress,ct);
            Activity=L["TexturesConverting"];
            var prepared=await Task.Run(()=>DarknessTextureInstall.PrepareAsync(chosen.Root,installer,textureWork,pngZip,ct,progress),ct);
            chosen=chosen with {Modules=[..chosen.Modules,prepared.Module],
                Choices=chosen.Choices with {SelectedModules=[..chosen.Choices.SelectedModules,"hd-textures"]}};
            packages[prepared.Module.Id]=prepared.Archive;
            }
            catch(Exception e) when(e is IOException or InvalidDataException or HttpRequestException)
            {
                if(portableKit||repair||!WarnDarkness(e.Message,L["SkipHdTextures"]))throw;
                chosen=chosen with {Choices=chosen.Choices with {SelectedModules=chosen.Choices.SelectedModules.Where(id=>id!="hd-textures").ToList()}};
            }
        }
        bool Confirm(ReconstructionWarning warning)=>ConfirmReconstructionMismatch(warning,ct);
        if(ManualExport&&!repair)
        {
            if(string.IsNullOrWhiteSpace(ExportParent))throw new IOException(L["ExportFolder"]);
            var destination=Path.Combine(ExportParent,$"Trilex-{chosen.GameId}-{catalog.Version}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}");
            var exported=await Task.Run(()=>ManualExporter.Export(chosen,packages,destination,installer,progress,ct,Confirm),ct);
            if(chosen.GameId!=MarthaRuntime.GameId)Psvr2ClientSetup.Export(exported);
            Activity=L["ExportDone"]+"\n"+exported;Percent=100;Log("Manual export complete: "+exported+"; source game unchanged");
            return;
        }
        if(chosen.GameId==PreSequelRuntime.GameId)PreSequelUserSettings.RequireGameConfig(Documents);
        var result=await Task.Run(async()=>repair?await installer.RepairAsync(chosen,packages,progress,ct,Confirm):await installer.InstallAsync(chosen,packages,progress,ct,confirmMismatch:Confirm,incremental:incremental),ct);
        Log("Verify installed files");var failures=await Task.Run(()=>installer.Verify(chosen.Root),ct);if(failures.Count>0)throw new IOException("Post-install verification failed: "+string.Join(", ",failures));
        if(chosen.GameId==PreSequelRuntime.GameId)
        {
            PreSequelUserSettings.Apply(Documents,LocalData);
            var seeded=PreSequelUserSettings.SeedVrSettings(LocalData);
            Log("Pre-Sequel game settings applied; starting VR options "+(seeded?"written":"kept"));
        }
        var exceptions=result.ReconstructionWarnings??[];
        Activity=CompletionText(result)+"\n"+RuntimeStatus(result.ExecutableConsent is not null);
        Percent=100;Log(exceptions.Count==0?"Install verified "+result.Version:"Install completed with user-approved reconstruction exceptions: "+exceptions.Count);
        }
        finally{foreach(var work in new[]{textureWork,handsWork})if(work is not null&&Directory.Exists(work)){Paths.AssertNoLinks(work);Directory.Delete(work,true);}}
    }
    private bool ConfirmReconstructionMismatch(ReconstructionWarning warning,CancellationToken ct)=>Application.Current.Dispatcher.Invoke(()=>
    {
        ct.ThrowIfCancellationRequested();Log("Reconstruction mismatch: "+warning.Describe());
        var accepted=MessageBox.Show(Application.Current.MainWindow,MismatchText(warning),L["MismatchTitle"],MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
        Log((accepted?"USER ACCEPTED":"USER DECLINED")+" reconstruction mismatch: "+warning.Describe());
        ct.ThrowIfCancellationRequested();return accepted;
    });
    internal string MismatchText(ReconstructionWarning warning)=>L["MismatchWarning"]+"\n\n"+warning.Path+"\n\nExpected SHA256: "+warning.ExpectedSha256+"\nActual SHA256: "+warning.ActualSha256;
    private async Task<(bool AllMatched,string Detail)> ScanDarknessBuild(GameLocation build,CancellationToken ct)
    {
        string detail;bool all=false;
        try
        {
            var matches=await Task.Run(()=>DarknessRendererScan.Scan(Paths.Safe(build.Root,Game.Executable)),ct);
            detail=string.Join("; ",matches.Select(m=>m.Name+"="+(m.Rva is int rva?$"0x{rva:X}":m.Count==0?"missing":"ambiguous")));
            Log("Darkness II renderer scan SHA256="+build.ExeHash+": "+detail);
            all=matches.Count>0&&matches.All(m=>m.Count==1);
            detail=ui=="pl"?$"Znaleziono {matches.Count(m=>m.Count==1)}/{matches.Count} sygnatur renderera.":
                $"Found {matches.Count(m=>m.Count==1)}/{matches.Count} renderer signatures.";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or BadImageFormatException or InvalidDataException or OverflowException)
        {
            Log("Darkness II renderer scan refused: "+ex.Message);
            detail=ui=="pl"?"Nie udało się przeskanować renderera.":"The renderer scan could not be completed.";
        }
        return (all,"\n\n"+detail+" "+(ui=="pl"?"Szczegóły: installer.log.":"See installer.log for details."));
    }

    internal string UnverifiedExecutableText(GameLocation build)=>L["UnverifiedWarning"]+"\n\n"+build.Root+"\nSHA256: "+build.ExeHash;
    internal string RuntimeStatus(bool unknownFingerprint)=>L[unknownFingerprint?"UnknownFingerprint":"KnownFingerprint"]+"\n"+L["RuntimeNotTested"];
    internal string CompletionText(InstallReceipt receipt)=>(receipt.ReconstructionWarnings?.Count??0)==0?L["Done"]+" v"+receipt.Version:L["InstalledExceptions"]+"\n"+string.Join("\n",receipt.ReconstructionWarnings!.Select(w=>w.Path));
    internal string VerificationText(List<string> failures,InstallReceipt? receipt)=>failures.Count>0?"Repair required: "+string.Join(", ",failures):(receipt?.ReconstructionWarnings?.Count??0)==0?L["Verified"]:L["VerifiedExceptions"]+"\n"+string.Join("\n",receipt!.ReconstructionWarnings!.Select(w=>w.Path));
    internal IProgress<ProgressInfo> BeginInstallProgress(string version)
    {
        readyToPlay=false;Activity=L[ManualExport?"ExportPreparing":"Installing"];Log((ManualExport?"Manual export started ":"Install started ")+version);
        string? lastProgress=null;
        // Preparation can dominate the runtime; phase percentages are not overall progress.
        // Keep one stable user-facing message and record details only on phase/item changes.
        return new Progress<ProgressInfo>(p=>{
            if(!Busy)return;
            if(p.Stage=="Delta")WorkDetail=(ui=="pl"?"Pliki do zmiany: ":"Files to change: ")+p.Item.Split(' ')[0];
            if(p.Stage=="TextureConvert"&&p.Total>0)WorkDetail=(ui=="pl"?"Przetworzone tekstury: ":"Textures processed: ")+p.Completed+" / "+p.Total;
            var detail=p.Stage+" · "+p.Item+(p.Stage=="TextureConvert"?" "+p.Completed+"/"+p.Total:"");if(detail!=lastProgress){lastProgress=detail;Log(detail);}
        });
    }
    public async Task Verify(CancellationToken ct)
    {
        var failures=await Task.Run(()=>installer.Verify(root),ct);
        var receipt=installer.Receipt(root);
        Activity=VerificationText(failures,receipt)+(receipt is null?"":"\n"+RuntimeStatus(receipt.ExecutableConsent is not null));
    }
    public async Task Recover(CancellationToken ct){await Task.Run(()=>installer.Recover(root),ct);Activity=L["Restored"];}
    private static string Documents=>Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    private static string LocalData=>Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public async Task Uninstall(CancellationToken ct){var owner=SafeReceipt(root)?.GameId;var kept=await Task.Run(()=>installer.Uninstall(root,ct),ct);
        if(owner==PreSequelRuntime.GameId)PreSequelUserSettings.Restore(Documents,LocalData);
        if(kept.Count>0)Log("Uninstall left files changed outside the installer in place: "+string.Join(", ",kept));
        Activity=L["Restored"]+(kept.Count==0?"":"\n"+L["KeptExternal"]+" "+kept.Count);plan=null;needsRepair=false;Changed(nameof(CanInstall));RefreshActions();await ScanLibrary(ct);}
    public async Task Update(CancellationToken ct)
    {
        await RefreshLatestCatalog(ct);
        if(!catalog.Games.Any(x=>x.Id==gameId)){gameId="singularity";GameRoot="";DetectionStatus="";Modules.Clear();Changed(nameof(SingularityOptions));Changed(nameof(DarknessOptions));Changed(nameof(LaunchLabel));}
        location=null;Changed(nameof(CanLaunch));RefreshModules();Invalidate();TrustStatus=L["Trust"]+" · "+catalog.Version;Activity=L["ReviewHint"];
    }
    public void ImportCatalog(string path){catalog=catalogs.Verify(File.ReadAllBytes(path));catalogEnvelope=catalogs.LastVerifiedEnvelope!;Paths.AtomicBytes(Path.Combine(Home,"catalog.signed.json"),catalogs.LastVerifiedEnvelope!);if(!catalog.Games.Any(x=>x.Id==gameId)){gameId="singularity";GameRoot="";DetectionStatus="";Modules.Clear();Changed(nameof(SingularityOptions));Changed(nameof(DarknessOptions));Changed(nameof(LaunchLabel));}
        location=null;Changed(nameof(CanLaunch));RefreshModules();Invalidate();TrustStatus=L["Trust"]+" · "+catalog.Version;Activity=L["ReviewHint"];}
    public void ImportPackages(IEnumerable<string> files)
    {
        var cache=Path.Combine(Home,"cache");Directory.CreateDirectory(cache);
        foreach(var file in files)
        {
            var hash=Paths.Hash(file);var modules=Game.Modules.Where(x=>Paths.Same(x.ArchiveSha256,hash)).ToList();
            // Empty metadata/INI-only ZIPs can legitimately have the same digest.
            if(modules.Count==0||!modules.Any(m=>m.State=="stable"&&new FileInfo(file).Length==m.DownloadBytes))throw new InvalidDataException("Package is unavailable or has wrong size");
            Paths.AtomicCopy(file,Paths.Safe(cache,hash.ToLowerInvariant()+".zip"));
        }
        Offline=true;Activity=L["Ready"];
    }
    private bool WarnDarkness(string detail,string warning)
    {
        var accepted=MessageBox.Show(Application.Current.MainWindow,warning+"\n\n"+detail,L["UnverifiedTitle"],
            MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
        Log((accepted?"USER ACCEPTED":"USER DECLINED")+" Darkness II: "+detail);
        return accepted;
    }
    public void Launch()=>Launch(start=>Process.Start(start));
    internal void Launch(Action<ProcessStartInfo> startProcess){
        // Run owns Busy while executing this action. CanLaunch is a UI availability
        // gate and therefore false here; validate ownership/consent independently.
        var receipt=SafeReceipt(root);
        if(!GameLauncher.CanLaunch(Game,location,receipt))throw new InvalidOperationException("Verify a managed installation first");
        var start=GameLauncher.CreateStartInfo(Game,location!,receipt!);
        Log("Launch requested: "+Game.Id+"; route="+(start.FileName.StartsWith("steam://",StringComparison.OrdinalIgnoreCase)?"Steam appmanifest":"direct EXE")+"; target="+start.FileName+"; cwd="+start.WorkingDirectory);
        startProcess(start);readyToPlay=true;}
    public void OpenLogs()=>Process.Start(new ProcessStartInfo(Home){UseShellExecute=true});
    public void Dispose(){cancellation?.Cancel();http.Dispose();}
}
